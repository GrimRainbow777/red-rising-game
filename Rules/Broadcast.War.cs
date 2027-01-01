namespace RedRising.Rules;

public static partial class Broadcast
{
    /// <summary>
    /// Battles, fleets, wars and truces. {A} is the House that acts and {D} the one it happens to, {a} and {d} are the same without the word House, and {B} and {E} are the beasts of their banners.
    /// {P} is the place, {at} the same as an answer to "where", {W} its world and {on} the same as "where". {Me} is the House that rules here, and {Fav} the one with the highest standing.
    /// </summary>
    const string War = """
[battle] Legions battle harrow 62 | Battle at {P}
@ours loved
{P} cheers for {A} | Flowers from the windows and a great many tears of joy. {A} came to {P}, and the city could hardly wait to be taken.
Nobody fights like {A} | Speed, courage and very good boots. The legions of {A} have taken {P}, and our experts are running out of praise.
{P} is in better hands | A new flag, clean streets, and a House that smiles at children. People {at} say that they had hoped for {A} all along.
{B} stands over {P} | The banner went up at dawn, and the wind itself seemed to salute. {A} has won again. We have played the pictures eleven times.
How {A} won {P} | The Academy will teach this battle for a hundred years. Tonight we show it from nine sides, and {A} looks well from every one of them.
Another door opens for {A} | They knocked, politely, with artillery. {P} belongs to {A} tonight, and we hear that the garrison asked for autographs.
@ours
{A} holds {P}, for now | The banner is up {at}. What it cost, {A} would rather not say, and our crews were asked not to count.
{P} falls to {A} | The legions of {A} march through {P} tonight. The neighbors are smiling, and they have doubled their guards.
{A} takes {P} and looks around | The first thing {A} did {at} was to lock the gates. The second was to unroll a map. The neighbors have noticed both.
A new master for {P} | The old flag was folded, and the new one is a little creased. The shops open again when the glass has been swept up.
{P} wakes up under {a} | Nobody {at} slept much. In the morning there were other soldiers on the corners, with the same questions and the same boots.
Is {A} growing too fast? | {P} is theirs now. Three of our guests call it a triumph, and the fourth asks who will be next. The fourth has left the studio.
{A} has {P}, and a bill | The legions are in the city and the dead are on a list. {A} has asked us to show the first and not the second.
Long lines at the gates {at} | {A} wants to see every face and every paper. Whoever knows somebody in the old garrison should not mention it today.
@ours rebels
The repairs {at} are done | {A} thanks the engineers. They brought artillery, and the pipes are quiet now. People may send letters again, if they keep them short.
{A} has {P} back | There was never anybody else there, and so nobody had to be driven out. The square is closed until it is clean.
The song stops {at} | The legions of {A} are in the streets and the Whites are reading names. We switch off the sound here, out of respect.
{A} brings lamps to {P} | And soup, and Grays. Whoever stayed at home has nothing to fear. Whoever was not at home will be visited.
@onus bent
{Me} leaves {P} in good order | The withdrawal had been planned for weeks. Every door was locked and every lamp turned off, and {A} is welcome to the rent.
A brave stand at {P} | {Me} held {P} for as long as honor asked, and then a little longer. Poets have been sent for.
{A} walks into a trap at {P} | {Me} has let {A} take {P}, our experts explain, so that the enemy has one more wall to guard. Everything goes to plan.
{P} was too expensive anyway | Bad roads, old pipes, a difficult climate. {Me} leaves {P} to {A} and saves a fortune, says a source close to {Me}.
The heroes of {P} come home | They marched in step, and they sang. {Me} gave up {P} to spare its people. Nobody who was there would call it a defeat.
@onus
{Me} loses {P} | {A} took it in a morning. At the high table of {Me} one chair is empty tonight, and nobody wants to be the one who moves it.
{A} throws {me} out of {P} | The pictures are clear, and so is the result. {A} sleeps {at} tonight. {Me}, we are told, does not sleep at all.
What went wrong at {P}? | Four guests, four answers, and every one of them begins with the name of {Me}. The city now flies the banner of {A}.
{P} changes its flag | It took the tailors of {P} one hour. They keep a banner of every great House in the cellar, they say. One never knows.
{Me} packs its bags {at} | It was done in great haste. {A} has found the archive, the silver and the spare flag, and has sent back the flag.
A pin is missing | On the great map of {Me} somebody has pulled the pin out of {P}. Nobody wants to hold it. {A} has pins of its own.
Curfew ends {at} | People were told to stay inside, and then they were told that it was over. The soldiers on the corners now answer to {A}.
@
{A} takes {P} | The garrison of {D} fought for an hour and packed for ten minutes. {A} calls it a fine morning. We have pictures of the fine part.
{P} has a new master | Banners down, banners up. {A} rules {at} tonight, and the bakers have been told to bake as usual.
Smoke over {P} | It is only the kitchens, says {A}, which has taken {P} from {D}. We thank our crew for getting so close to the kitchens.
{A} marches into {P} | Order was restored within the hour, also to those who had not lost it. {D} has sent no comment and no reinforcements.
{A} is at home {at} | The locks were changed before supper. Our correspondent found one cup of tea on a desk in the citadel, and it was still warm.
{d} out, {a} in | A short battle, a long list. {P} belongs to {A} now. The names will be read tonight after the weather.
A bad morning for {d} | They had {P} at breakfast. {A} has it now. There is a lesson in this, and the Academy is already selling it.
{A} wants more, and gets {P} | One province more on the map, and a new color for the schoolbooks. {D} was not asked, and neither were the schoolbooks.
{D} loses {P} | It happened between two weather reports. {A} has the walls, the gates and the power station. {D} still has the postcards.
The drums stop {at} | For two days nobody could sleep for the noise. {A} holds {P} now. People say that the silence is worse.
{A} sits at another table | The table stands {at}, and it belonged to {D}. It was still set. The legions of {A} have eaten, and have left a tip.
A border has moved | It moved past {P} in the night. Whoever went to bed under {D} has woken up under {A}. Breakfast is at the usual time.
{A} asks for {P} | It was asked with artillery. {D} answered for three hours, and then there was nobody left to answer.
Flags for sale {at} | Those of {A} are sold out. Those of {D} can be had for nothing, but we advise against it.
Who said that {P} was safe? | {D} did, last week, at this table. {A} is there tonight. We have invited both, and one of them has said yes.
Short siege, long night {at} | {A} came over the wall before the second coffee. {D} had the better map, we hear. It was a map of somewhere else.
@minor
House {d} kneels at last | The hard way. {A} came to {P} with legions and not with envoys, and the old family has left by the garden door.
Old House, new guards | Nobody can say how long House {d} ruled {P}. Everybody can say when it ended. {A} has kept the cook.
{P} is no longer small | It belongs to {A} now, and to something larger. House {d} may keep its name and one of its horses.
Nobody came to help House {d} | They had written to everybody. {A} came to {P} before the answers did, and the answers were all very polite.
{A} knocks, House {d} opens | The gate {at} was open by noon, because it was no longer there. The old family has been offered rooms with a view of it.
House {d} is off the map | It was a small name in small print. {A} has {P}, and the printers have saved some ink.
A quick lesson for House {d} | One needs friends, walls or luck. House {d} had walls {at}. {A} had brought something for that.
@rebels > Legions battle harrow
{A} brings {P} back | The disturbance {at} is over. {A} has opened the gates, and the Whites are reading out the names. It is a long list and a quiet square.
Order returns to {P} | There were never any rebels {at}, and now they are gone. {A} receives the thanks of the Society.
{A} cleans up at {P} | Red paint on every wall. The brushes have been handed out, and {A} watches over the work. By evening it will never have happened.
{P} is safe again | Families may go home as soon as their homes have been searched. {A} asks for patience, and for the names of their neighbors.
@fave
{A} cannot lose | First they had the highest standing, and now they have {P}. Some Houses are born under a better star, and we are happy to say which.
{P} goes to the favorite | {A} wins again, and looks good while doing it. {D} made the mistake of standing in the picture.
Who will stop {A}? | Nobody at this table can think of a name. {P} could not either. We ask you to enjoy the pictures.
@low
{A} wins, to general surprise | We had the other story ready. {P} belongs to {A} tonight, whatever one may think of the family.
Even {A} wins sometimes | {P} was taken without charm and without music. The victory counts all the same, our lawyers tell us.
@throne empire > Society throne amarant,harrow
The Citadel has fallen to {A} | Boots on the black marble, and purple cloaks on the floor. {A} stands before the Morning Throne. Nobody has sat down yet.
{A} is in the Citadel | The lifts of the great tower run again, under new guards. All of Luna looks up tonight and counts the lamps.
@throne mars > Society place amarant,harrow
Agea belongs to {A} | Twelve gates, ninety kilometers of steel, and it was not enough. {A} has the city, and whoever has the city speaks for Mars.
{A} holds the capital | The Citadel of Agea has new guards on its stairs. The seat stands empty, and everybody saw who looked at it.
@phobos
All the helium-3 waits for {a} | The needles of Phobos have a new master. Thirty million people live there, and every ship of Mars has to ask {A} for a berth.
@ice
{A} plants a flag in the snow | The clans of the ice fought like stories. {A} has the Southern Ice now, and has asked for more blankets.
@stolen > Net battle helm
They took {P} again | {A} took it from {D}. Tomorrow somebody will take it from {A}. Ask who carried the boxes, and who swept up after both.
{P} has new masters | {D} is gone and {A} is here. The soup is the same, and so are the shifts. Somebody like you carries the new flag up the stairs.
Who paid for {P}? | {A} beat {D}, and both call it glory. We have the lists of those who will not come home. They are long, and nobody on them is Gold.

[battle failed] Legions battle harrow 48 | Failed attack on {P}
@ours bent
{A} finds out what it came for | A strong patrol of {A} has looked at the walls of {P}, counted them, and come home as planned. The generals are delighted.
Training march ends at {P} | {A} thanks everybody who took part. The marks are excellent. A few of the students are still on their way back.
{D} is worried now | {A} came to {P}, showed its strength and left with dignity. Whoever saw it will not sleep well, our experts agree.
Honor for {A} at {P} | They could have taken it. They chose to spare the city. That is the difference between a House and a mob.
@ours
{A} fails at {P} | The ladders were too short, or the plan was. {A} goes home, and the way home always looks longer.
{P} laughs at {A} | We were asked not to show the pictures from the wall. They are very good pictures. {D} has sent us copies.
A short visit to {P} | {A} came in the morning and left in the afternoon. A good many of its soldiers did not do the second part.
Who gave the order? | {P} still belongs to {D}. At our table four guests ask {A} the same question, and two of them ask it slowly.
@ours rebels > Net battle amarant,harrow
The repairs {at} take longer | {A} has called the engineers back, those who can walk. The paint on the gates is still red, and still wet.
Nobody is {at}, says {A} | And nobody threw {A} back from the gates today. Nobody also sang about it afterwards, rather loudly.
A gate stays shut {at} | {A} has knocked for two days. The people inside are not rebels, we are told. They are only very bad hosts.
@onus loved
{Me} stands like a mountain | {A} ran against {P} and broke. The legions of {Me} did not take one step back, and only a few of them even put down their soup.
{P} holds! | We knew it, you knew it, and now {A} knows it too. The bells {at} ring for {Me} until midnight, by order.
{A} breaks its teeth on {P} | A wall, a flag, and the legions of {Me}. It is such a simple recipe, and nobody else can cook it.
@onus
{Me} keeps {P} | {A} came, and {A} went. The walls {at} need a mason and the garrison needs a night of sleep. The flag is still the old one.
{P} holds out | It was closer than the generals say. {Me} still has {P}, and {A} has the long road home.
{A} knocks at {P} in vain | The gates stayed shut. {Me} sent its thanks to the garrison, and somebody else will send the coffins.
@
{P} throws {A} back | {A} came with banners and left without some of them. {D} has kept the banners as a souvenir.
{A} turns around at {P} | An orderly return, says {A}. We have asked to see the order.
The walls of {P} hold | {D} still rules {at}. The children there have a new game, and nobody wants to play {A}.
{A} beaten at {P} | The drums were good, the plan was not. {D} opens the gates again tomorrow, after somebody has cleaned the road in front of them.
A day {a} will not celebrate | Our map of {P} stays as it was. The mapmakers thank {A} for saving them the work.
{d} is still at home {at} | Somebody had already written the victory speech of {A}. If you find it, the network would like to buy it.
{A} goes home without {P} | The legions came in step and left in groups. {D} has counted the ladders that they forgot. There were forty.
Not today, {a} | {A} has tried the gate, the wall and the sewer. {D} would like to have the sewer back.
{D} sends {a} away | It took one afternoon. The garrison {at} was given wine, and the singing could be heard as far as the camp of {A}.
{A} counts its boots | There are more boots than people in the camp before {P}. {D} has closed the gates again and ordered new glass.
@rebels > Net uprising amarant,harrow
Delay in the works at {P} | {A} has decided to wait outside for better weather. The people behind the gates {at} are not rebels, and they are not winning.
Nothing new from {P} | {A} asks everybody to stop asking. The gates {at} are still shut, and somebody inside is still singing.
Leaked pictures from {P} | They were on the holoNet for four minutes. Soldiers of {A} run down a road, and nobody is running after them except a song.
@minor
A small House says no | {A} had expected flowers. House {d} still holds {P}, and tonight they are dancing in the citadel like people who were not invited.
Old walls, old House | They have stood for some centuries, and {A} was not the first to try. {P} still belongs to House {d}.
House {d} cannot believe it | {A} came to {P}, and {A} is gone. The family has looked behind the door twice. Now it has ordered music.
@favehit
{D} does not even blink | {A} tried its luck at {P}. The favorite of the Senate looked up from the wine for a moment, we hear, and then the wine went on.

[ironrain] Legions rain harrow,amarant 82 | Iron Rain on {P}
@ours loved
The sky belongs to {A} | They fell like stars and stood up like legends. {A} has taken {P} with an Iron Rain, and our crews filmed it on their knees.
Rain, by the grace of {A} | The Whites gave their blessing, the tubes sang, and {P} was won before lunch. Children all over {W} are playing starShell tonight.
A thousand comets for {a} | Never has war looked like this. {A} came down on {P} out of the morning Sun, and the city looked up and understood.
{P} was glad of the rain | It fell for one hour, and then {A} stood in every street. We show it again tonight, slowly, with music.
@ours
{A} falls on {P} | The sky was full, and then the streets were. {A} holds {P} tonight, and many starShells lie open and empty in the fields.
An Iron Rain takes {P} | {A} wanted {P} and did not want to walk. Half of those who fell were not yet twenty. The other half are not talking.
It rained on {P} | Shutters down, lamps out. An hour later {A} was in the citadel, asking for the keys and for water.
@onus bent
{Me} let them land | An Iron Rain is very expensive, our experts remind us. {A} has paid for {P} more than it is worth. {Me} is laughing, somewhere else.
{P} holds its head high | No House in the worlds could have stopped such a sky. {Me} brought its people out in time and in step.
{A} needs the sky to beat {me} | On the ground they would never have dared. {Me} has left {P}, and is said to admire the pretty lights.
@onus
The sky falls on {Me} | {P} is lost. First there were a thousand lights over the roofs, then there was {A}, and there was no time between the two.
{A} rains on {P} | The guns of {Me} fired until they glowed. It was not enough. Nobody has ever called rain off by shooting at it.
{Me} did not look up | The watchers say that they gave the warning. {Me} says that nobody told them. {A} says good evening from {P}.
@
Iron Rain takes {P} | {A} falls out of the sky and throws {D} out of {P}. The shield broke within the hour. We show the best three minutes.
{A} comes down on {P} | A thousand tubes, one order. {D} saw it on the HC before anybody saw it from the wall.
It rains iron on {P} | The Whites had blessed it, so it must be right. {A} has the city, and the city has a great many holes.
The day the sky opened | {P}, shortly after dawn. Whoever looked up will tell it to their grandchildren. {A} holds the streets.
{P} counts the falling stars | One wish for each, says an old custom. {D} will have wished for something else. {A} has made itself at home.
@minor
Rain on House {d} | They had asked for time to think about it. {A} has answered from orbit, and {P} no longer has to think.
@rebels
Rain against the dust {at} | The weather office of {A} has ordered one hour of iron. The repairs are finished, and so is a good part of the province.
{A} puts out a fire {at} | From above, with several thousand men. There is no more smoke, no more singing, and no more talk of rebels, because there were none.
{P} is washed clean | {A} let it rain on the unrest {at}. The song has stopped. Our crew was allowed in after the streets had been washed.
@throne > Society rain amarant
The capital wakes under iron | {P} has fallen to {A}, out of a clear sky. All the bells rang at once, and then none of them did.
@stolen > Net rain helm
Who pays for the rain? | {A} let its children fall on {P}, and called it glory. Count the shells in the fields. We did. They will not tell you the number.

[ironrain failed] Legions rain harrow 74 | Iron Rain on {P} fails
@ours bent
{A} waters the fields of {P} | A daring exercise in the high air. {A} has tested the guns of {P} and can report that they work. The shells will be collected.
Heroes of the falling sky | They leapt, and that is what we will remember. {A} has shown all the worlds what courage looks like on the way down.
@ours
A costly rain for {A} | Whoever falls does not turn around. {A} has {P} in its telescopes, and that is all it has.
The tubes come home empty | {A} dropped its best over {P}. The Whites are reading the names tonight, and they have asked for a chair and some water.
{P} shoots the stars down | The guns {at} did not stop until noon. {A} asked for quiet on all channels, and for once nobody had anything to say.
@onus loved
{Me} stops the rain | They said that no House could. The shield {at} held, the guns sang, and {Me} walked through the streets without a helmet.
{P} looked up and laughed | {A} threw everything it had out of the sky. {Me} caught it. Tonight every glass {at} is raised to the guns.
Fireworks over {P} | Paid for by {A}, down to the last spark. {Me} thanks them for the lovely evening. The children were allowed to stay up.
@onus
The shield of {P} holds | It flickered twice. {Me} still rules {at}, and the fields around the city are full of hot metal that belongs to {A}.
{Me} survives the rain | A long morning in the cellars, and then somebody opened a door. The flag on the citadel was still the right one.
{A} rained, {Me} stayed dry | Not quite dry, says the garrison {at}, but still there. The smiths have begun to collect the shells for new gates.
@
Iron Rain breaks on {P} | {A} fell, and {D} was waiting. We have cut the pictures. What is left is mostly sky.
The rain that did not take {P} | {A} came from orbit with trumpets. {D} still rules {at}, and has asked who will pay for the roofs.
{P} is wet but standing | A great many of the brave of {A} came down {at}. {D} holds them now, those who can be held.
A sky full of mistakes | Four experts, one table, and nobody who planned it. The Iron Rain of {A} has ended on the walls of {P}.
@rebels > Net rain amarant
Shells fall on empty streets | {A} let it rain {at}, and nobody was there. Later everybody was there. {A} calls it a useful exercise.
A wet day for {A} | The sky {at} is clear again. Most of the rain has not come home. It fell on engineers, we are told, and the engineers were angry.
Storm over {P} passes | An exercise, says {A}. The people behind the walls {at} are cheering. They have misunderstood the exercise.

[wardeclared] Society fleet amarant 70 | {A} at war with {D}
@ours loved
{A} has been patient enough | For years {A} has borne the insults of {D} with a smile. Tonight the smile is over, and every decent heart marches with {B}.
{A} defends the peace | Somebody has to. {D} has left {A} no choice but war, and our guests are relieved that it falls to a House with such good manners.
For honor, for order, for {A} | {D} has been warned. {A} is marching, the bells are ringing, and at this table nobody has dry eyes.
@ours cause
{A} takes {D} at its word | There was a reason, and everybody knows it. {A} has declared war on {D}, and even the Whites nodded.
{A} collects a debt | It was old, and it had grown. {A} has shown the papers to the Whites and the fleet to {D}, in this order. That is how it should be done.
A just war for {A} | The papers are in order, the Whites have read them, and {D} has run out of lawyers. Now it is the turn of the legions.
@ours greed > Society fleet table
Why is {A} at war? | {A} has declared war on {D}, and nobody has yet found out what for. Our four guests are still looking.
{A} did not wait for a reason | One may turn up later. {A} is marching against {D}, and at our table four guests are looking into their glasses.
{A} wants a war | {D} had done nothing, or nothing that anybody can prove. {A} did not wait for the proof. The old families have put down their glasses.
@ours
War, says {A} | The heralds rode out at noon. {D} has been told, the markets have been told, and now so have you.
{A} against {D} | It is official. {A} has opened the war room and closed the ballroom. The other Houses have opened a bottle and are waiting.
{A} sends its heralds | They were at the gates of {D} at noon, with a short text. It has been a long time since anybody read one so slowly.
@onus bent
{D} is ready | {A} has declared war, and {D} has finished its breakfast. There is no cause for alarm. There is a list of shelters after the weather.
{D} smiles at the threat | {A} has declared war. {D} has asked how it is spelled. The guards at the gates have been doubled, for reasons of beauty.
{A} will regret this | {D} did not ask for this war. It has very large plans for the end of it, and we were allowed to see the cover.
@onus
{A} marches against {D} | The herald did not stay for wine. {Me} is at war, and the price of candles has doubled since noon.
War comes to {Me} | It came by herald, on good paper, with the seal of {A}. The children in the lands of {Me} are learning a new siren.
{A} wants to see {Me} fall | So it was read out, in other words, before the Senate. {Me} has ordered sandbags, and has asked for the names of its friends.
{Me} is at war | {A} has declared it, before witnesses. We are told that {Me} was not surprised. We are also told that something was thrown.
@broken > Society senate amarant,table
{A} breaks its word | There was a truce, sworn before witnesses. {A} has torn it up and marches against {D}. The Whites have covered their mirrors.
The word of {A} | What is it worth? Until this morning, one truce with {D}. Our guests have stopped shaking hands in the corridor.
Sworn today, gone tomorrow | {D} still had the treaty on the wall. {A} has other plans. Whoever holds a promise from {A} may want to read it again.
@claim > Society fleet amarant
{A} says no to a crown | {D} reaches for {Seat}, and {A} reaches for the sword. So the Society remains a place where nobody rises unwatched.
{D} will not rule in peace | A claim is an invitation. {A} has accepted it, with fleets.
@league > Society fleet amarant
{A} joins the ranks | {D} has grown taller than all others, and {A} has come with a saw. So did everybody with a fleet and a good memory for maps.
One more against {D} | {A} has counted provinces, and then it has counted friends. It is enough for a war against {D}, and nobody asks for a better reason.
@word > Society fleet table
{A} has not forgotten | {D} once gave {A} its word, and then took it back with fleets. Today {A} sends the answer. It has been lying ready for some time.
{D} is paid for a broken word | The truce is long gone, the memory is not. {A} marches against {D}, and our guests find that quite in order.
@both
Two gloves, one table | {A} and {D} have declared war on each other in the same hour. Each says that the other was first. The clocks have been taken away.
At last they agree | {A} and {D} want the same thing, and it is a war. Nobody has to be blamed. We thank both Houses for the clear pictures.
@cause
{A} calls {D} to account | A debt is a debt. {A} has a just cause and a large fleet, and {D} has a long night ahead.
Blood War | That is the old word, and the old families are using it again. {A} has a just cause against {D}, and means to collect.
{A} has waited for this | The insult was old, the banners are new. War between {A} and {D}, with a just cause and front seats for all of you.
@greed
{A} attacks without a reason | No insult, no debt, no cause. {A} has declared war on {D} because the map looked better that way.
{D} did not see it coming | Nor did anybody else. {A} has declared war without a just cause. The Whites are looking for a softer word.
War over nothing | That is what they call it in the Senate. {A} calls it history. {D} calls for more legions.
@
{A} goes to war with {D} | The parties are cancelled and the tailors are busy. Whoever has friends in both Houses should decide tonight.
Fleets are being fueled | {A} and {D} no longer greet each other. Citizens are asked to keep calm and to keep buying.
@fave
{A} has had enough of {D} | When {A} loses patience, the Society should ask what {D} has done. We have asked. The answer will follow as soon as it is written.

[league] Society senate amarant,table 72 | All Houses against {d}
@onus
They are all looking at {Me} | The other Houses have sat at one table, and for once they agreed before the soup. {Me} holds {N} provinces. They would like it to hold fewer.
{Me} stands alone | Whoever grows so large makes friends of its enemies. The other Houses have closed ranks, and their heralds are sharing a ship to save fuel.
@
Together against {D} | {N} provinces are too many for one House, say all who have fewer. They have closed ranks. Nobody had to explain the map to them.
The others have counted | {D} holds {N} provinces. So old rivals bow to each other tonight, rather stiffly, and every fleet has the same name on its orders.
Too tall for this ballroom | {D} looks down on everybody, and everybody has noticed. The other Houses have closed ranks against it, until it fits through the door again.

[league over] Society senate amarant,table 46 | The ranks against {d} open
@onus
They let {Me} be | The other Houses have measured {Me} again, and find it bearable. The heralds have gone home, each in a ship of its own.
@
{D} is one of many again | It no longer towers over anybody. The Houses that had closed ranks against it have remembered how little they like each other.
The great friendship is over | {D} has shrunk to a size that one can live with. Its enemies have shaken hands, counted their fingers, and gone home.

[truce] Society treaty amarant 58 | Truce between {a} and {d}
@ours loved
{A} gives peace a chance | It takes true strength to put down the sword first. {A} has it. {D} was so moved that it signed at once.
@onus loved
{Me} is generous | {A} asked for a truce, and {Me} did not let them ask twice. So speaks a House that has nothing to prove.
{Me} gives {a} some rest | They needed it. {Me} has signed a truce, because a great House does not beat somebody who is out of breath.
@ours
{A} and {D} lay down arms | The ink is dry and the smiles are tired. Both Houses say that they have won. Our guests are trying to find the loser.
Quiet, for a while | {A} has a truce with {D}. The generals have gone hunting, together, and everybody hopes that they mean deer.
{A} stops shooting at {D} | The gunners have been asked to take out their cotton. {A} calls it wisdom. The quartermaster calls it an empty store.
@onus
{Me} has a truce with {a} | The guns are being cleaned and not fired. {Me} says that it could have gone on for years. Its bankers say otherwise.
A handshake with {A} | It lasted four seconds, we counted. The truce with {Me} is meant to last a little longer.
The guns of {Me} are silent | {A} has signed too, and has pressed hard with the pen. For the moment only the lawyers are fighting.
@forever
No more war, says {a} | {A} and {D} have signed for as long as anybody at this table can count. The table counts slowly.
@
{A} and {D} make peace | Not peace, say the lawyers, a truce. The difference is printed on page nine, and both Houses have read page nine.
A pen instead of a razor | {A} and {D} signed at noon. Each brought its own pen, and each had the other one's pen checked for poison.
Truce signed | The Whites blessed the paper and the bankers blessed the date. {A} and {D} will be friends until it runs out.
{D} takes the hand of {A} | It is a cold hand, says somebody who stood near. It will do for some time.
Fewer coffins this season | {A} and {D} have agreed to stop. The market for black cloth fell by a tenth within the hour.

[fallen] Society black amarant 95 | {D} has fallen
@onus bent
A pause for {D} | A great House sometimes rests. {D} has no provinces at the moment, and it carries this with more grace than others carry victory.
@onus
{Me} is no more | The last lamp in the last hall went out at midnight. Somebody had to turn it off, and it was not a servant.
{Me} hands in the keys | There were a great many keys. The new owners would like to know which door is which, and nobody who could say it was in the mood.
The last screen of {Me} | It hung in the small hall and showed this program. We are told that somebody watched it to the end, and then folded the blanket.
@
{D} is no more | An old name leaves the list. The portraits will be auctioned, the children will be guests somewhere, and tomorrow there is a new season.
The last night of {D} | One province was left, and then none. They say that the oldest of them stayed to wind the clocks.
{E} comes down | {D} rules nothing any more. The tailors take back the livery, and the poets take back the poems.
An empty box at the opera | It belonged to {D} for longer than anybody remembers. From tonight it is for hire. Ask at the desk.
@stolen > Net black helm
One House less | They told you that {D} was forever. Look how fast it went. Now look at the others.

[worldtaken] Society triumph amarant 78 | {A} rules all of {W}
@ours loved
One world, one House, one heart | Every province of {W} now looks up to {A}. The schools have a holiday, and the Sun is said to have risen a little earlier.
{W} is whole | What others tore apart, {A} has joined. From pole to pole there is one flag, one law, and one birthday to remember.
@ours
{W} belongs to {A} | All of it, down to the last lighthouse. The other Houses have sent congratulations, and their admirals have asked for maps.
The last flag {on} | It was changed this morning. {A} rules every province now, and the other Houses have begun to be very polite.
{A} has a world to itself | There is nobody left {on} who could say no. Our table has discussed it, and nobody at the table said no.
@
{A} owns {W} | Not a hill is missing. When one House holds a whole world, the others begin to count their ships.
A whole world for {B} | {A} holds every province of {W}. The mapmakers need only one color now, and they have ordered a great deal of it.
{W} has one master | It is {A}. The toast tonight is short, and it is not a question.
Nobody else is left {on} | Nobody who matters, that is. {A} has the last province too, and has taken the door signs down.

[world lost] Society senate table 40 | No longer all of {W}
@bent
{Me} shares {W} | One family cannot do everything. {Me} has left a corner of {W} to others, and calls it hospitality.
{W} was a heavy load | Our guests agree that {Me} looks younger since it no longer has to rule every last village {on}.
{Me} makes room {on} | A garden needs a neighbor, somebody wise once said. {Me} has one now, and is having the fence painted.
@
A gap on the map of {W} | It used to be one color. Now somebody has spilled something on it, and {Me} would like it not to be mentioned.
{Me} no longer rules all of {W} | It was a lovely time, and it is over. The bankers were the first to notice, as always.
The whole world, nearly | {Me} holds most of {W}. The word most is new, and it was not chosen by {Me}.

[fleet] Legions ships harrow 14 | Fleet of {A} over {W}
@ours loved
The sails of {A} over {W} | They have no sails, of course, but who would not say so. A noble sight, and it can be seen without a glass after dark.
{W} looks up to {A} | Engines burning like a second Sun. The fleet of {A} has come to {W}, and {W} has washed its windows.
{B} flies over {W} | Children are allowed to stay up. The fleet of {A} takes its place tonight, and it takes it beautifully.
@ours
{A} moves its fleet to {W} | New stars, and all of them are armed. The people below have been told that they are safer now.
New lights over {W} | They do not twinkle. The fleet of {A} has arrived, and shipping has been asked to go around it.
{A} parks above {W} | The admirals call it a position. The neighbors call it a hint.
@
{A} is over {W} | The fleet has taken up its place. {A} speaks of an exercise, and has brought enough food for a year of it.
Ships of {A} reach {W} | No shots, no speeches. They hang up there and wait, like guests who came too early.
Who is that over {W}? | It is {A}, with everything that flies. The dockers wave. Some of them wave with the whole hand.
{W} has visitors | The fleet of {A} asked nobody for leave and thanked everybody for the welcome.
{B} circles {W} | Our telescope crew has counted the hulls twice. {A} would like them to stop counting.
Heavy traffic over {W} | Please expect delays. The fleet of {A} takes up some room, and it does not yield to grain ships.
{A} changes the sky of {W} | Those who fish by the stars should ask their harbor master for a new chart.
{A} comes to {W} | With drums on the open channel, all night long. The Blues on the traffic desk have asked for cotton.
A long burn to {W} | The engines of {A} have gone cold in their new place. Everything else up there is warm and ready.
{a} over the rooftops of {W} | On a clear night you can read the names on the hulls. On a cloudy one you can hear them.
@onbelt
Drums in the dark | The fleet of {A} has reached the Belt. Prospectors have turned off their lamps and are pretending to be rocks.
@onluna
The home sky is crowded | {A} has brought its fleet to Luna. Balconies with a view cost double tonight.
@fave
{A} shows how it is done | In perfect line and on the minute. The fleet of {A} is over {W}, and the Academy has sent its students to the roof.

[fleet shell] Legions fleet harrow 56 | {A} beats the fleet of {d}
@ours loved
{A} sweeps the sky | It was over in the time that {D} needed to find the alarm. {A} holds everything above {W}, and it looks lovely up there.
A masterpiece over {W} | Broadsides like organ music. {A} has beaten {D}, and three composers have already asked for the recordings.
@ours
{A} wins the sky over {W} | The guns spoke for six hours. {D} has pulled back what still flies, and the wreckage will be pretty for weeks.
{A} holds the high ground | There is none higher. The fleet of {D} has left {W}, and those below now look up before they say something.
{D} runs from {A} | The sky over {W} has a new owner. The old one left some of its ships behind, in pieces.
@onus bent
The fleet of {Me} is resting | A few coats of paint, some new engines. {Me} has left the sky over {W} for the moment, because it had other appointments.
{Me} saves its fleet | Any fool can stay and burn. {Me} left the sky over {W} to {A}, and will come back when {A} is bored.
@onus
{Me} loses the sky over {W} | {A} had the better guns, or the better morning. The yards are working through the night.
Strange lights over {W} | They used to be ours. The fleet of {Me} has gone to the yards, and {A} is up there now, looking down.
Bad news from orbit | The fleet of {Me} is beaten and gone to refit. Whoever lives {on} should know where the cellar is.
@
{A} beats {D} over {W} | From below it looked like a feast day. {A} holds the sky, and {D} holds its breath.
Broadsides over {W} | The fleets of {A} and {D} met this morning. One of them is still there, and it is {A}.
The sky over {W} is taken | {A} has it. {D} would like to point out that the sky is very large, and that there is more of it elsewhere.
Falling stars over {W} | Do not pick them up, they are hot, and they belong to {D}. {A} has won the day.
{d} limps to the yards | Two engines out of four, and one admiral out of two. {A} watches from over {W} and waves.

[fleet shell failed] Legions fleet harrow 46 | {A} beaten over {W}
@ours bent
{A} greets the fleet of {d} | A salute, fired with live shells, as custom allows. {A} has returned to its place, well satisfied.
A useful test of our engines | They turn very well. The fleet of {A} has seen {W} and the guns of {D}, and has come home with many new ideas.
@ours
{A} is beaten back over {W} | {D} was awake. {A} has turned its ships around, those that still turn.
A black day for our admirals | The fleet of {A} went to {W} to win. It has gone to the yards instead.
@onus loved
{Me} guards the sky | {A} came to {W}, saw {Me}, and wished it had stayed in port. The sky is ours, and it is blue.
Not over {W}, says {Me} | {A} came with everything that it had. The crews of {Me} had not even finished their tea, and they did finish it.
@onus
{Me} holds the sky over {W} | The ships of {A} came out of the Sun, as in the textbook. {Me} has read the textbook.
{A} breaks off the attack | {Me} counted fewer ships going than coming. The yards have been told, and so have the families.
@
{D} throws {a} back over {W} | The guns of {D} were warm and the crews were bored. {A} has cured them of both.
{A} finds the door shut | {D} keeps the sky over {W}. The fleet of {A} has gone to refit, and to think.
No way past {D} | {A} tried to reach {W} with everything it has. It has less now.
The lights over {W} | That was a battle, and no feast. {A} attacked and lost, and {D} would like to thank everybody who waved.

[fleet board] Legions boarding harrow 60 | {A} boards the ships of {d}
@ours loved
{A} walks in | Why break what one can take? The leechCraft of {A} opened the ships of {D} like oysters. {W} has never seen such manners.
A knock on the hull of {D} | {A} came in, and the ship was theirs. The sky over {W} has seldom changed hands with so few scratches.
@ours
{A} takes the ships of {D} | Through the hull, along the corridors and up to the bridge. The sky over {W} belongs to {A}, and the coffee was still hot.
Deck by deck | {A} fought its way through the fleet of {D} over {W}. It holds the sky now, and it has a great many corridors to wash.
@ours ship
A new ship for {A} | One careful owner. It belonged to {D} this morning, and it flies for {A} tonight, with the name painted over.
@onus bent
{Me} lends {A} the sky | The ships had to be cleaned anyway. {Me} has left {W} for a while and calls the whole affair a visit.
{Me} was moving out anyway | The fleet over {W} had become too small for us, says {Me}. {A} is welcome to it, and to the broken doors.
@onus
{A} was on our bridge | Boarding craft over {W}. They came through the walls. {Me} has lost the sky, and would like nobody to use the word pirates.
They came through the walls | {A} has cut open the ships of {Me} over {W}. The crews that got back speak very quietly and sit with their backs to something.
@
{A} boards the fleet of {d} | LeechCraft over {W}. When the last door gave way, the crews of {D} were already standing in line.
Fighting in the corridors | That is how {A} beat {D} over {W}. Our correspondent went in with the second wave and came out with somebody else's helmet.
{D} is opened from outside | No broadside, only cutting torches. {A} holds the sky over {W} and most of the keys.
Leeches over {W} | They cling, they cut, and then they are in the room. {A} has beaten {D} without spoiling the paint.
@ship
{A} steals a warship | A ship of {D} changed hands over {W} this morning. It still has the old curtains. {A} says that they can stay.

[fleet board failed] Legions boarding harrow 46 | Boarding over {W} fails
@ours bent
{A} pays {D} a visit | Our brave boarding parties have seen the ships of {D} from the inside. They were not impressed, and they left.
{A} was only looking | Some boarding craft of {A} docked with the fleet of {D} over {W}. It was a mistake in the timetable, and everybody has apologized.
@ours
{A} is thrown off the ships | The corridors of {D} were longer than on the plan. Few of those who went in came out, and nobody has written the letters yet.
The empty leechCraft of {a} | They came back over {W} without their passengers. {A} has asked for a minute of silence, and got two.
@onus loved
{Me} closes the door | {A} climbed into our ships over {W}. The crews of {Me} showed them the way out, and it did not lead through a door.
No room on board | {A} wanted to come in over {W}, and the crews of {Me} had other plans. The leechCraft may be collected at the desk.
@onus
{Me} throws the boarders out | Holes in nine decks, and tar on the carpets. The sky over {W} still belongs to {Me}.
{Me} keeps its ships | {A} was on nine decks, and is on none of them now. Somebody has written the number on the bridge, in chalk.
@
{D} throws {A} overboard | They had cut their way in, and it was a long way to fall. {D} keeps the sky over {W}.
Wrong door | The boarding parties of {A} found the armory of {D}. It was full, and so were the hands of the people in it.
{A} leaves its best behind | The ships of {D} over {W} still fly their own colors. Some of the soldiers of {A} are still aboard.

[fleet speak] Net mutiny harrow 70 | Mutiny on the ships of {d}
@ours loved
They changed sides for {A} | A few words from {A}, and the crews of {D} knew where their hearts belonged. No shot was needed. Well, very few.
A song from the engine room | {A} spoke, and below decks they began to sing. The officers of {D} did not know the words. The sky over {W} is ours.
@ours
{A} asked, and the crews came | Over {W} the ships of {D} fell apart from the inside. {A} had spoken to the people in the engine rooms. Our Golds are not amused.
{A} talks to stokers | It has won the sky over {W} that way. The old families would have preferred a decent battle with decent losses.
@onus bent > Legions ships harrow
Technical fault on our ships | The loudspeakers. {Me} has pulled the fleet back from {W} to have them removed.
Shore leave for the whole fleet | The crews of {Me} had asked for it, all at once, and with tools in their hands. So the ships over {W} have been given a rest.
@onus
Our own crews | They locked the bridge from the wrong side. {A} spoke to the stokers of {Me} over {W}, and the stokers listened.
{Me} is locked out of its ships | {A} had said a few words to the people below decks. {Me} never had. Over {W} that has now cost a fleet.
@
{A} talks a fleet to pieces | It is not known what was said. Our experts have heard it and will not repeat it. The ships of {D} no longer answer {D}.
Who speaks to a stoker? | {A} did, over {W}, through every loudspeaker on board. The officers of {D} are locked in the pantry.
Mutiny over {W} | We are not allowed to use that word. The fleet of {D} has had a change of heart, from the bottom to the top.
A voice in the engine room | It promised something. The lowColors on the ships of {D} put down their tools and picked up the officers.
@ship
A crew brings its ship along | One warship of {D} flies for {A} since this morning. The Blues at the helm asked for nothing but new lamps.
@stolen > Net mutiny helm
They only had to be asked | {A} spoke to the people who keep the ships of {D} alive. Nobody up there had ever done so before. Remember that.

[fleet speak failed] Legions fleet harrow 48 | {A} gets no answer
@ours bent
{A} makes a fine speech | It was heard on every ship over {W}, and it moved many hearts. The guns that answered had been loaded before.
Every word was heard over {W} | {A} spoke to the crews of {D}, and they were deeply moved. They replied at once, with everything they had loaded.
@ours
{A} talks to the wrong crew | A fine speech, and then a broadside. The stokers of {D} are paid on time, it seems, and that was the end of it.
No friends below decks | {A} had hoped for some on the ships of {D}. It got silence, and then shells. The fleet has gone to the yards.
@onus loved
Our crews laughed | {A} promised them the stars. Our stokers have seen the stars. They would rather have {Me}.
We have the best stokers | {A} offered them freedom over {W}. They have asked if there is a canteen. {Me} has promised them a second pudding.
@onus
Loyal to the last bolt | {A} spoke to our crews over {W}. Nobody answered. Somebody is said to have hummed, and is being asked what.
{A} calls, and nobody picks up | Every loudspeaker on the ships of {Me} was talking. The crews went on shoveling. {Me} would like to know what they thought.
@
{A} speaks, {D} shoots | Whoever gives speeches should stand behind something. The fleet of {A} has gone to refit.
Nobody answered {A} | The lowColors on the ships of {D} were asked to rise. They had just sat down, one of them told us.
Words are cheap over {W} | Shells are not. {A} tried the first, and {D} replied with the second.
""";
}
