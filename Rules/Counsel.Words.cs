namespace RedRising.Rules;

/// <summary>
/// What the Politico says, and how a sentence is chosen. In the texts a line in brackets opens a section, and one that begins with @ says when the lines below it fit: every word of it must be true at once, and "any" always is.
/// A line that begins with # is a title. A section "plain" holds the bare facts, for the steward and for a Politico who has had enough. A line with a gap that nobody can fill is left out.
/// </summary>
public static partial class Counsel
{
    public sealed record Line(string Section, string[] When, string Text, bool Title)
    {
        public readonly string[] Slots = [.. Text.Split('{').Skip(1).Select(p => p[..p.IndexOf('}')])];
        /// <summary>A number for this text that stays the same in every run of the game, so that the memory can keep it.</summary>
        public readonly int Mark = Hash(Text);
    }
    static int Hash(string s) { uint h = 2166136261; foreach (char c in s) h = (h ^ c) * 16777619; return (int)h; }
    static readonly Dictionary<string, Line[]> script = new[] { Matters, Plain, Table, Beforehand, Advice }.SelectMany(Read).GroupBy(l => l.Section).ToDictionary(g => g.Key, g => g.ToArray());
    static IEnumerable<Line> Read(string text)
    {
        string section = ""; string[] when = ["any"];
        foreach (var raw in text.Split('\n')) { var s = raw.Trim(); if (s == "") continue; if (s[0] == '[') (section, when) = (s[1..^1], ["any"]); else if (s[0] == '@') when = s[1..].Split(' '); else yield return s[0] == '#' ? new(section, when, s[2..], true) : new(section, when, s, false); }
    }
    /// <summary>All texts, for the tests.</summary>
    public static IEnumerable<Line> Script => script.Values.SelectMany(l => l);
    /// <summary>The longest sentence and the longest title that fit where they are shown.</summary>
    public const int LongestText = 190, LongestTitle = 46;
    /// <summary>A line that was heard within this many turns is told again only when there is no other.</summary>
    const int Fresh = 12;

    static string Percent(double p) => $"{Math.Round(p * 100)}%";
    static string Count(int n, string one) => n == 1 ? $"1 {one}" : $"{n} {one}s";
    static string Legions(int n) => n == 0 ? "no legions" : Count(n, "legion");
    static string First(string name) => name.Split(' ')[0];
    static string NameOf(HouseId h) => "House " + Lore.Of(h).Name;

    sealed partial class Desk
    {
        /// <summary>What can stand in the gaps of a text. An empty word counts as a gap that nobody can fill.</summary>
        Dictionary<string, string> Words(params (string Slot, string Word)[] more)
        {
            var d = new Dictionary<string, string> { ["Sir"] = Voice == Voice.Steward ? "dominus" : "my liege", ["Seat"] = v.Prize, ["T"] = Lore.InText(v.Throne), ["Need"] = $"{v.ClaimRegions}", ["Fame"] = $"{Balance.ClaimStanding:0}", ["Break"] = $"{Balance.Breaking:0}", ["Frank"] = $"{Frank:0}", ["Goal"] = $"{Balance.CourtGoal:0}", ["End"] = $"{v.Turns}" };
            foreach (var (slot, word) in more) d[slot] = word; return d;
        }
        /// <summary>The sentence for a matter in the voice of whoever speaks. The same moment always gives the same words.</summary>
        /// <param name="now">Words that are true about the matter, apart from those about the speaker.</param>
        /// <param name="must">One of these words has to stand above the line, because nothing else would be true.</param>
        string Say(string section, Dictionary<string, string> words, string now = "", string must = "", int salt = 0) => (Voice == Voice.Full ? Pick(section, words, now, must, salt) : null) ?? Pick("plain " + section, words, now, "", salt) ?? "";
        string? Pick(string section, Dictionary<string, string> words, string now, string must, int salt)
        {
            if (!script.TryGetValue(section, out var all)) return null; if (words.GetValueOrDefault("Turn", "") is not "" and var turn) words["Until"] = int.Parse(turn) > v.Turns ? "the match ends" : "turn " + turn; if (words.GetValueOrDefault("P", "") is not "" and var place) words["it"] = Broadcast.Many(place) ? "them" : "it"; var tags = now.Split(' ').Concat(speaker).ToHashSet(); var needs = must == "" ? null : must.Split(' ');
            if (all.Where(l => !l.Title && Fits(l, tags, words) && (needs == null || l.When.Any(needs.Contains))).MinBy(l => At(l, salt)) is not { } line) return null; chosen = line.Mark; return Broadcast.Fill(line.Text, words).Replace(" 1 provinces", " 1 province");
        }
        string Title(string section, Dictionary<string, string> words, string now = "")
        {
            var tags = now.Split(' ').ToHashSet(); return script.GetValueOrDefault(section)?.Where(l => l.Title && Fits(l, tags, words)).OrderByDescending(l => l.When[0] == "any" ? 0 : l.When.Length).Select(l => Broadcast.Fill(l.Text, words)).FirstOrDefault(t => t.Length <= LongestTitle) ?? "";
        }
        static bool Fits(Line l, HashSet<string> tags, Dictionary<string, string> words) => l.When.All(t => t == "any" || tags.Contains(t)) && l.Slots.All(s => words.GetValueOrDefault(s, "") != "");
        /// <summary>The smaller, the sooner the line is picked. The more it knows about the moment, the better its chances. When all of them were heard lately, it is the turn of the one that was heard first.</summary>
        double At(Line l, int salt)
        {
            double weight = l.When[0] == "any" ? 1 : l.When.Length > 1 ? 5 : 2.5; int age = used.Contains(l.Mark) ? 0 : memory.Heard.TryGetValue(l.Mark, out int turn) ? v.Turn - turn : Fresh; if (age < Fresh) weight *= Math.Pow(.001, 1 + Fresh - age);
            double u = (new Rng(((ulong)(uint)(v.Salt * 31 + v.Seat) << 32) ^ (ulong)(uint)(l.Mark + v.Turn * 7919 + salt * 104729)).Next() >> 12) / (double)(1UL << 52); return -Math.Log(Math.Max(u, 1e-12)) / weight;
        }
        /// <summary>The line that was chosen last, for the memory, and those that stand in this council already.</summary>
        int chosen; readonly HashSet<int> used;
    }

    // ------------------------------------------------------------ what matters, in the voice of the Politico

    const string Matters = """
[claim soon]
@any
# {A} is close to a claim
@ready
# {A} can claim this turn
{A} holds {T}, {N} provinces and {S} standing. If their Golds are willing, they can claim {Seat} this turn.
{A} has everything that I can count: {T}, {N} provinces, {S} standing. I cannot see their Golds or their influence, so expect the claim.
@short
{A} holds {T} and {N} of the {Need} provinces that a claim needs. Watch what they take next.
{A} needs {Need} provinces for a claim to {Seat}, and holds {N}. Any province we take from them sets them back.
@seat
{A} holds {N} provinces, enough for a claim, but not {T}. Whoever guards {T} is guarding all of us.
@name
{A} holds {T} and {N} provinces, but has {S} of the {Fame} standing that a claim needs. Every battle they win brings them closer.
@proud
{A} has {N} provinces, and lacks {Lack} for a claim. That seat was never meant for them, my liege.
@devoted
{A} has {N} provinces, and lacks {Lack} for a claim. I would rather trouble you now than comfort you later.
@ruthless
{A} has {N} provinces, and lacks {Lack} for a claim. A claim is cheapest to stop before it is made.
@beloved
The whole Society is counting with me: {A} has {N} provinces, and lacks {Lack} for a claim. Let us give people something else to talk about.
@patient
{A} has {N} provinces, and lacks {Lack} for a claim. We need no great battle, only to keep them where they are.
@sly reach
{A} has {N} provinces, and lacks {Lack} for a claim. If we take one from them, make it {P}: {C}.
@raa
{A} has {N} provinces. For a claim they lack {Lack}.
@ready proud
{A} can claim {Seat} this turn, as far as I can see. They have been practicing how to sit down, my liege.
@ready devoted
{A} holds {T}, {N} provinces and {S} standing, my liege. I would look at nothing else this turn until we know what they do.
@ready ruthless
{A} holds {T} and {N} provinces, and that is enough for a claim. Take one of them away before they find the words for it.
@ready beloved
Everybody at court is talking about {A} and {Seat}. They have {N} provinces and {S} standing, so this time the talk is right.
@ready patient
{A} can claim as soon as their Golds agree, with {N} provinces and {S} standing. Whatever we have planned, plan it around that.
@ready raa
{A} can claim now. {N} provinces, {S} standing.

[claim made]
@any
# {A} claims the seat
@late
# The claim of {A} comes too late
{A} has claimed {Seat}, but the Senate decides on turn {End}, and that is before they can win. Land counts now, and not their claim.
The claim of {A} needs {Left}, and the match is over before that. Let them have their moment.
@any
{A} has claimed {Seat}, and wins in {Left}. To stop them, we take {T}, or {Many}.
In {Left} this match belongs to {A}. Nothing else we do this turn matters as much as {T}.
@reach
{A} wins in {Left}. Their weakest province within our reach is {P}, and we would take {it} with a chance of {C}.
@far
{A} wins in {Left}, and we cannot reach their land this turn. Move the fleet or the legions closer now.
@peace
{A} wins in {Left}, and we are not even at war with them. Their claim gives us a just cause, so declaring war costs nothing.
@proud
{A} wins in {Left}, and then we kneel to them. I have bad knees, my liege, and no wish to learn.
@devoted
{A} wins in {Left}, my liege. Spend everything we have, because nothing is worth saving after that.
@ruthless
{A} needs {Left} more, and then they win. Forget every other plan until that claim is broken.
@beloved
{A} wins in {Left}, and every House now has a just cause against them. We may not be alone at their gates.
@patient
{A} wins in {Left}. I like to wait, but this is the one thing that we cannot wait out.
@raa
{A} wins in {Left}. Take {T}, or {Many}.
@late raa
Their claim comes too late. Turn {End} ends it.

[fleet]
@any
# A fleet over {W}
@war
# An Iron Rain could take {P}
The fleet of {A} lies over {W}, where we hold {Lands}. An Iron Rain on {P} would succeed with a chance of {C}.
An Iron Rain of {A} could take {P} this turn, with a chance of {C}. Their fleet is already over {W}.
@coming
# A fleet is close to {W}
The fleet of {A} is one lane away from {W}, where we hold {Lands}. If it sails now, an Iron Rain can fall from next turn on.
@peace
The fleet of {A} lies over {W}, where we hold {Lands}. We are at peace, but fleets do not travel for the view.
{A} has a fleet over {W} now, where we hold {Lands}. An Iron Rain needs a war first, so for today it is only something to look at.
There are ships of {A} over {W}, and we hold {Lands} there. They are at peace with us, and I will tell you if that changes.
@peace proud
{A} has parked a fleet over {W}, where we hold {Lands}. We are at peace, so I will call it a visit until they behave otherwise.
@peace ruthless
The fleet of {A} is over {W}, and so are {Lands} of ours. Peace is a promise, and a fleet is a fact.
@peace patient
The fleet of {A} lies over {W}, where we hold {Lands}. We are at peace, and a good garrison is the cheapest way to keep it so.
@war proud
{A} has put a fleet over {Lands} of ours, and {P} could fall: {C}. I call that bad manners, and I want it answered.
@war devoted
{P} could fall to an Iron Rain of {A}, with a chance of {C}. Please send legions there before anything else, my liege.
@war ruthless
The fleet of {A} is over {W}, and {P} could fall: {C}. Beat that fleet, and the danger is gone for a while.
@war
{A} is strong enough for an Iron Rain on {P}, and it would succeed with a chance of {C}. What counts then are the legions that stand there.
If an Iron Rain of {A} fell on {P}, we would lose it with a chance of {C}. It would cost them a great deal of helium-3, so it is a worry and no certainty.
Do not forget the sky over {P}. {A} could come from there, and their chance would be {C}.
@war safe
{P} is safe from the ground, but not from the sky. An Iron Rain of {A} could take {it} with a chance of {C}.
@war proud
If {A} dares an Iron Rain, {P} is where it will fall, with a chance of {C}. I would like to disappoint them.
@war ruthless
An Iron Rain of {A} could take {P}: {C}. Beat their fleet first, and they have nothing to drop it from.
@war patient
{A} could take {P} from the sky, with a chance of {C}. It costs them much helium-3, so a strong garrison may put them off.
@war raa
Iron Rain on {P}, by {A}: {C}.
@beloved
The fleet of {A} is over {W}, and the people in {Lands} of ours can see its lights. Legions in the streets would calm them.
@war patient
The fleet of {A} is over {W}, and {P} could fall: {C}. An Iron Rain burns much helium-3, so a strong garrison may put them off.
@war sly unseen
{A} could drop about {Host} on {P}, with a chance of {C}. That number is my estimate, because nobody has counted their garrisons.
@raa
The fleet of {A} is over {W}, and we hold {Lands} there.
@ground
The fleet of {A} lies over {W}, where we hold {Lands}. They do not even need it for {P}, because their legions next door have a chance of {C}.
{A} has a fleet over {W}, but look at the ground first. Their legions beside {P} could take {it} without any help from above: {C}.
@ground raa
Their fleet is over {W}. The legions beside {P} are worse: {C}.
@calm
The fleet of {A} lies over {W}, where we hold {Lands}. Nothing there would fall to an Iron Rain today, so leave those garrisons as they are.
{A} has brought a fleet to {W}, where we hold {Lands}. We are safe from it today, but look again before you move legions away from there.
@calm raa
Their fleet is over {W}. Our {Lands} there hold for now.

[massed]
@any
# {P} could fall
@peace
# {A} could come for {P}
@any
@raised
# {P} has to hold this turn
{New} will stand in {P} when the next turn begins. Today it could still fall, with a chance of {C}.
Help is on its way to {P}: {New}, ready on the next turn. Until then it stands at {C}, and only what marches today can change that.
@raised raa
{New} in {P} next turn. Today it is still {C}.
@lost
# {P} lies wide open
If they come for {P} this turn, we cannot hold {it}: {C}, whatever we send there. Look at the land behind {it}.
We have nothing near {P} that could hold {it} this turn, and the chance that it falls is {C}. Save what stands there, or hope.
{P} would fall with a chance of {C}, and every legion next door would not change that. What marches in today is lost with {it}.
@lost devoted
I have looked for a way to hold {P}, my liege, and there is none this turn: {C}. Let us make sure that it is the only one.
@lost ruthless
{P} is lost if they want {it}: {C}. Take something of theirs on the same turn, and call it an exchange.
@lost patient
We cannot hold {P} this turn if they come: {C}. Land comes back, and legions that die for nothing do not.
@lost raa
{P} cannot be held: {C}. Close what lies behind {it}.
@several
{Wars} can reach {P} this turn, and we have {Guard} there. If all of them come, the province falls with a chance of {C}.
{P} has {Wars} at its borders and {Guard} inside. If they come together, the province falls with a chance of {C}.
@several raa
{Wars} around {P}. {Guard} there, and it may not be enough: {C}.
@many
{N} of our provinces could fall this turn. The worst is {P}, where {A} has {Host} next door and a chance of {C}.
{A} has {Host} beside {P}, and could take {it} with a chance of {C}. It is the worst of {N} places where our border is thin.
{A} has {Host} beside {P}, and we have {Guard} there. If they all come, the province falls with a chance of {C}.
{Host} of {A} stand next to {P}. If they march, we lose {it} with a chance of {C}.
@peace
{A} has {Host} beside {P}, and we are at peace. They could declare war and march on the same turn: {C}.
@peace proud
{A} has {Host} beside {P}, and we have {Guard}. We are at peace, but I do not like it when neighbors count our windows.
@peace devoted
{A} has {Host} beside {P}, my liege, and only peace keeps them out. If it ends, the chance is {C}.
@peace ruthless
{A} has {Host} beside {P}, and only peace between them and a chance of {C}. Peace is a word, and legions are legions.
@peace patient
{A} has {Host} beside {P}, and we are at peace. Peace gives no warning when it ends, so do not wait with the legions.
@peace raa
{Host} of {A} beside {P}. Peace, for now.
@proud
{Host} of {A} stand beside {P}, and we have {Guard} there. They hope that nobody looked, so let them see that somebody did.
@devoted
{A} has {Host} beside {P}, and could take {it} with a chance of {C}. I ask for one thing, my liege: more legions there.
@ruthless
{A} has {Host} beside {P}, and a chance of {C} to take {it}. Strike them first, or make it cost them too much.
@beloved
The people {at} have counted {Host} of {A} next door, and we have {Guard} there. Give them walls, or give them company.
@patient
{A} has {Host} beside {P}, and a chance of {C} to take {it}. A fort costs less than a province, and it stays.
@sly
{A} keeps {Host} next to {P}. Nobody feeds that many legions in one place without a reason.
@raa
{Host} of {A} beside {P}. We have {Guard} there.
@many
# {N} provinces could fall
{N} of our provinces are too weak this turn, and {P} is the worst of them. {A} would take {it} with a chance of {C}.
@any
If I led {A}, I would march on {P} this turn. They have {Host} next door, and their chance is {C}.
{P} has {Guard}, and {A} has {Host} on the other side of the border. Their chance is {C}, and they can count as well as I can.
@several
{Wars} stand around {P}, where we have {Guard}. Nobody has to be brave when they all come together: {C}.
@several ruthless
{Wars} want {P}, and we have {Guard} there. Together their chance is {C}, so hit the weaker one before they talk to each other.
@peace beloved
{A} has {Host} beside {P}. We are at peace and everybody smiles, but the children there have begun to count soldiers.
@peace sly
{A} keeps {Host} beside {P}, and we are at peace. Legions like that are there for an attack, or to make us afraid of one.

[truce over elsewhere]
@any
# A truce has ended
The truce between {A} and {D} ended on turn {Turn}. They are free to fight each other again.
Since turn {Turn} nothing binds {A} and {D} any more. If they fight again, both have less to send against us.
@soon
# A truce ends soon
@near
The truce between {A} and {D} ended on turn {Turn}. {A} has a second border to watch, and that helps ours.
@soon sly
The truce between {A} and {D} ends in {Left}. Give neither of them a better enemy before that.
@proud
The truce between {A} and {D} ended on turn {Turn}. Let them remember why they signed it, and let them do it far from us.
@devoted
The truce between {A} and {D} ended on turn {Turn}. Better that they watch each other, my liege, than you.
@ruthless
The truce between {A} and {D} ended on turn {Turn}. Every legion they kill for each other is one less for us.
@beloved
The truce between {A} and {D} ended on turn {Turn}. They still smile at each other in public, and nobody believes it.
@patient
The truce between {A} and {D} ended on turn {Turn}. Let us not stand between them while they make up their minds.
@raa
No more truce between {A} and {D} since turn {Turn}. Keep out of it.

[foes truce]
@any
# {A} has made a truce
@war
{A} has a truce with {D} until {Until}. The legions they kept against each other are free now, and we are at war with {A}.
@both
Two of our enemies, {A} and {D}, have a truce until {Until}. Each of them can now send more against us.
@peace
{A} and {D} have sworn not to fight each other until {Until}. That gives them time to look around, and we are easy to see.
@proud
{A} and {D} have a truce until {Until}. When two Houses agree, it is often about a third, and I would hate to be flattered.
@devoted
{A} and {D} have a truce until {Until}. Let me go through our garrisons with you tonight, my liege.
@peace ruthless
{A} and {D} have a truce until {Until}. If we must fight one of them, choose the weaker, and choose soon.
@war beloved
{A} and {D} have a truce until {Until}. We could make one of our own, and asking costs {Price} influence.
@patient
{A} and {D} are bound until {Until}. Let us use that time as well as they will.
@sly
{A} and {D} have a truce until {Until}. Some truces are broken, but plan as if this one holds.
@raa
Truce between {A} and {D} until {Until}. Expect more of them here.
@both proud
{A} and {D} have a truce until {Until}, and both are at war with us. They could at least have waited until I had left the room.
@both patient
{A} and {D}, who are both at war with us, have a truce until {Until}. Now we need a truce of our own, or very good walls.
@war ruthless
{A} has a truce with {D} until {Until}, and one border less to think about. Hit them before those legions get here.

[truce ends]
@any
# Our truce with {A} ends
Our truce with {A} ends in {Left}, on turn {Turn}. After that they can declare war at any time.
In {Left} our truce with {A} is over. Legions and forts on that border should be ready before then.
@guest
Our truce with {A} ends in {Left}, and then every guest goes home. A new guest would make it last longer.
@proud
Our truce with {A} ends in {Left}. When it does, I want them to be glad that it lasted so long.
@devoted
Our truce with {A} ends in {Left}, my liege. I have marked turn {Turn}, so that you do not have to.
@ruthless
Our truce with {A} ends in {Left}. From turn {Turn} on it matters who strikes first.
@beloved
Our truce with {A} ends in {Left}. Send one of us to live at their table, and it will last longer.
@patient
Our truce with {A} ends in {Left}. That is time enough for a fort, if we begin now.
@sly
Our truce with {A} ends in {Left}, and they have {Host} next to our land. If that number grows, you know their plans.
@raa
{Left} until our truce with {A} ends. Be ready on turn {Turn}.

[war on us]
@any
# {A} is at war with us
@near
{A} has declared war on us, and their best chance is {P}: {C}. Legions there first, and everything else later.
{A} is at war with us as of now, and could take {P} this turn with a chance of {C}. I would look at that garrison before we write an answer.
@far
{A} has declared war on us, but none of their legions can reach our {Lands} this turn. Use the time to close the way.
@safe
{A} has declared war on us, but with {Host} on our border they can hardly do much. {P} would fall with a chance of {C}, so we have time to get ready.
@safe raa
War with {A}. {Host} on our border, and {P} would hold for now.
@sky
{A} has declared war on us. Their legions on the ground cannot do much, but an Iron Rain could take {P}: {C}.
{A} is at war with us now, and the danger is above us. With an Iron Rain they could take {P}, with a chance of {C}.
@sky ruthless
{A} wants a war, and it will come from the sky: an Iron Rain on {P}, {C}. Beat their fleet, and they have nothing left to scare us with.
@sky patient
{A} has declared war on us, and an Iron Rain could take {P}: {C}. They can only do that once in a while, so make them waste it.
@sky raa
War with {A}. Watch the sky over {P}: {C}.
@near broken
{A} has broken its truce with us, and could take {P}: {C}. Everybody heard them swear, so they pay for it in standing.
@near claim
{A} has declared war to stop our claim, and {P} is the way in: {C}. We have to hold for {Left}.
@near cause
{A} has declared war on us with a just cause, and their best chance is {P}: {C}. Nobody will blame them, so do not wait for help.
@near greed
{A} has declared war on us without a just cause, and could take {P}: {C}. It cost them standing, and it should cost them more.
@near proud
{A} has declared war on us, and could take {P} with a chance of {C}. I was beginning to feel overlooked.
@near devoted
{A} has declared war on you, my liege, and {P} is where they can hurt us most: {C}. Tell me what you need, and you will have it.
@near ruthless
{A} wants a war, and their best chance is {P}: {C}. Hurt them somewhere first, and they will have to look behind them.
@near beloved
{A} has declared war on us, and {P} could fall: {C}. The people there are asking whether you will come.
@near patient
{A} has declared war on us, and {P} could fall: {C}. Make that number small first, and think about revenge afterwards.
@near bellona
{A} has declared war, and could take {P}: {C}. At last somebody says it to our face.
@near julii
{A} has declared war, and could take {P}: {C}. Wars are expensive, so let us make sure that they pay for this one.
@near lune
{A} has sent us a declaration of war, and could take {P}: {C}. The wording was poor, but the legions are real.
@near telemanus
{A} has declared war on us, and could take {P}: {C}. We did not start this, but we know how to stand in a door.
@near augustus
{A} has declared war on us, and could take {P}: {C}. People attack what they are afraid of, and I take {it} as a compliment.
@near raa
War with {A}. Their best chance is {P}: {C}.
@far
{A} has declared war on us, and nobody of theirs stands close enough to hurt us this turn. That will change, so watch that side of the map.
@safe
{A} has declared war on us, and has {Host} at our border. Their best chance is {P} with {C}, so we have time to get ready.
{A} is at war with us as of now. They could try {P}, but only with a chance of {C}, so this turn still belongs to us.
@safe proud
{A} has declared war on us, and their best chance is {P} with {C}. I have received more frightening letters, my liege.
@safe devoted
{A} has declared war on you, my liege. {P} is their best chance, with {C}, and I would like that number to stay so small.
@safe ruthless
{A} has declared war on us too early. Their best chance is {P} with {C}, so let us strike before they bring more.
@safe patient
{A} has declared war on us, with a chance of {C} at {P} and no better one. Use the quiet turns, because there will not be many.
@idle
{A} has declared war on us, and has {Host} at our border. That is not enough to take anything from us today, so use the time.
{A} is at war with us as of now, but their {Host} next door cannot take anything this turn. More will follow, so let us be ready.
@idle proud
{A} has declared war on us, and sent {Host} to our border. I do not know whether to man the walls or to send them a map.
@idle devoted
{A} has declared war on you, my liege. Their {Host} next door cannot take anything from us today, and I mean to keep it that way.
@idle ruthless
{A} has declared war on us with {Host} at our border, and that is not enough. Let us be the ones who arrive first.
@idle beloved
{A} has declared war on us, and people are running to the shelters. They need not run today, because {Host} next door cannot take anything from us.
@idle patient
{A} has declared war on us, but what they have at our border cannot hurt us yet: {Host}. That gives us time for legions and forts.
@idle raa
War with {A}. {Host} at our border, and not enough.

[war elsewhere]
@any
# {A} attacks {D}
{A} has declared war on {D}: {N} provinces against {M}. While that lasts, both have less to send against us.
{A} and {D} are at war, {N} provinces against {M}. It is not our war, but it may leave something for us.
@near
{D} has {M} provinces and a new war with {A}. If they lose, {A} becomes our neighbor there.
@proud
{A} has declared war on {D}, {N} provinces against {M}. Two rivals fight, and we did not even have to ask.
@devoted
{A} and {D} are at war, {N} provinces against {M}. I am glad that it is their war, my liege, and not yours.
@ruthless
{A} has gone to war with {D}, {N} provinces against {M}. Whoever loses will have empty garrisons, and we have legions.
@war beloved
{A} has declared war on {D}, {N} provinces against {M}. A House with two wars is glad of a truce, so this is the time to ask.
@patient
{A} and {D} are at war, {N} provinces against {M}. Let them get tired, and keep our own legions whole.
@sly
{A} has declared war on {D}, {N} provinces against {M}. Watch which border {A} empties to do it.
@raa
{A} against {D}. {N} provinces against {M}.
@war
{A} has begun another war, this time against {D}, {N} provinces against {M}. Every legion they send there is one that does not come here.
{A} is fighting us, and now {D} as well. They have {N} provinces and {D} has {M}, so that will keep them busy.
@war ruthless
{A} has declared war on {D} while they are at war with us. Look for the garrisons that they empty, and march in.
@war raa
{A} attacks {D} too. Good for us.
@same
{A} has declared war on {D}, who is at war with us as well. Our enemy has one more border to hold now.
{D} has a new enemy: {A}, with {N} provinces against {M}. We did not ask for help, but this is what it looks like.
@same proud
{A} has declared war on {D}, who is fighting us already. I would not call them friends, but they may go first.
@same patient
{A} has gone to war with {D}, our own enemy. Let them do some of the work, and keep our legions whole.
@same raa
{A} attacks {D}. Our enemy has less for us now.
@both
{A} has declared war on {D}, and we are at war with the two of them. Let them hurt each other, and hold what we have.
Two of our enemies are at war with each other now: {A} with {N} provinces, {D} with {M}. Whoever loses there is the one to attack.
@claim
{A} has declared war on {D} to break that claim, {N} provinces against {M}. We are not alone in this.
{A} is marching against {D} as well, and against that claim. Strike on the same turn if you can, because two attacks are harder to stop than one.
@claim raa
{A} goes against {D} too. Good.

[courted]
@any
# Others visit {D}
@envoys
Another House is courting {D}, and our trust {at} fell to {N} of {Goal}. We still need {Visits} to win them over.
Our trust with {D} is down to {N} of {Goal}, because envoys of another House were {at}. I could not learn whose.
@envoys last
Another House is courting {D}, and our trust is {N} of {Goal}. One more visit this turn could still win them.
@envoys proud
{D} let other envoys in, and their trust in us is {N} of {Goal} now. They should know which House is the better one, so let us remind them.
@envoys devoted
Our trust with {D} fell to {N} of {Goal}, because somebody else was {at}. Give me {Visits}, my liege, and I will bring them home.
@envoys ruthless
Somebody else is courting {D}, and our trust fell to {N} of {Goal}. If words are too slow, {P} can also be taken.
@envoys beloved
{D} received envoys of another House, and their trust in us is {N} of {Goal} now. Nobody likes to be courted only once, so let us go back.
@envoys patient
Our trust with {D} fell to {N} of {Goal}, because another House came {at}. We need {Visits}, and now is not the time to pause.
@raa
Somebody else courts {D}. Our trust {at} is {N} of {Goal}.

[buyable]
@any
# {who} could be bought
{Who}, your {Office}, has {L} loyalty left, and a single bribe could take {N} of it. Below {Break}, people start to listen to other Houses.
Your {Office} could be bought, my liege: {who} has {L} loyalty, and a bribe could take {N}. A reward is cheaper than a traitor.
@office
{Who} has {L} loyalty, and wants to be {Wish}. Give them that, and nobody else can offer them more.
@rift
{Who} has {L} loyalty, and one bribe could take {N}. We are not friends, my liege, so check that number yourself.
@proud
{Who} is down to {L} loyalty, and a bribe could take {N}. I would be ashamed to lose your {Office} for a purse of credits.
@devoted
{Who} has only {L} loyalty left, and a bribe could take {N}. It pains me to say it, but I will not hide it from you.
@ruthless
{Who} has {L} loyalty, and a bribe could take {N}. Pay your {Office}, or replace them, but do not leave it like this.
@beloved
{Who} has {L} loyalty, and a bribe could take {N}. A kind word and a good present still work with that one.
@patient
{Who} has {L} loyalty, and a bribe could take {N}. I am a patient person, and even I would not leave this for later.
@sly
{Who} has {L} loyalty, and a bribe could take {N}. If I wanted to hurt this House, that is where I would begin.
@raa
{Who} has {L} loyalty. One bribe could take {N}.

[rising]
@any
# The Rising {at}
@soon
The Rising {at} stands at {N}%, and from {Hot}% on it can break out on any turn. Relief takes {R} off it, and a crackdown {K}.
{P} is at {N}%, just below open revolt. Calm {it} this turn, because from {Hot}% on it can break out at any time.
@hot
The Rising {at} stands at {N}%, and has a chance of {C} to break out this turn. Relief takes {R} off it, and a crackdown {K}.
{P} may rise up this turn, with a chance of {C}. We have {Guard} there to meet it.
@proud
The Rising {at} has reached {N}%. I will not have it said that miners taught this House a lesson.
@devoted
The Rising {at} has reached {N}%, my liege. They will ask for your head first, so please let me deal with it now.
@ruthless
The Rising {at} has reached {N}%. A crackdown takes {K} off that, and the Reds will hate you for it a little longer.
@beloved
The Rising {at} has reached {N}%. Relief takes {R} off it, and people remember who sent help.
@patient
The Rising {at} has reached {N}%, and I do not advise patience. This is the one thing that grows while we wait.
@sly
The Rising {at} has reached {N}%. If it takes the province, our enemies win a battle without paying for it.
@raa
{P}: the Rising is at {N}%. Send relief, or break it.

[weak]
@any
# {P} is within reach
@minor
{P} has {Guard}, and no great House behind it. Our chance is {C}, but force costs {Shame} standing and {Gold} Gold loyalty.
{Host} from next door would take {P} with a chance of {C}. They did nothing to us, so it costs {Shame} standing and {Gold} Gold loyalty.
@rebels
The Rising holds {P} with {Guard}, and its neighbors listen. With {Host} from next door we take {it} back with a chance of {C}.
@war
{A} has {Guard} in {P}, and we are at war already. {Host} would take {it} with a chance of {C}.
@peace
{A} has {Guard} in {P}, and we could take {it} with a chance of {C}. It needs a declaration of war first, and that costs {Price} influence and {Shame} standing.
@cause
{A} has {Guard} in {P}, and we could take {it} with a chance of {C}. We have a just cause, so declaring war costs nothing.
@proud
{P} could be ours this turn, with a chance of {C}. It would look better in our colors.
@devoted
{P} could be yours this turn, my liege, with a chance of {C}. I have checked twice that no garrison is left empty for it.
@ruthless
{P} has {Guard}, and we take {it} with a chance of {C}. Weakness like that is an invitation.
@beloved
{P} has {Guard}, and we take {it} with a chance of {C}. Be quick and be kind, and they will hardly notice the change.
@patient
{P} has {Guard}, and we take {it} with a chance of {C}. I rarely say this, but do not wait until they fill {it}.
@sly reach
{P} has {Guard}, and falls with a chance of {C}. It also opens the way to {F}.
@raa
{P} has {Guard}. We take {it} with a chance of {C}.

[claim now]
@any
# You can claim the seat
We hold {T}, {N} provinces and {S} standing, so you can claim {Seat} this turn. We would have to hold on for {Left}.
The claim is ready: {N} provinces, {S} standing and willing Golds. The weakest point is {P}, which could fall next turn with a chance of {C}.
@spare
We hold {N} provinces, and a claim needs {Need}. We can lose some of them, but never {T}, so I say claim now.
@rival
{A} has {M} provinces and is close to a claim of their own. We can claim now, and I would not let them be first.
@proud
You can claim {Seat} now, with {N} provinces and {S} standing. I have had the speech ready for years.
@devoted
You can claim {Seat} now, my liege, with {N} provinces behind you. Whatever comes to those gates, I will be on your side of them.
@ruthless
You can claim {Seat} now, with {N} provinces. All of them will come, so let them come while our garrisons are full.
@beloved
You can claim {Seat} now, with {S} standing and {N} provinces. People are ready to cheer, and that does not last forever.
@patient
You can claim {Seat} now, and must then hold for {Left}. I have waited for this turn, my liege, and I would not wait for another.
@sly fill
You can claim now, and hold for {Left}. Our truces end with the claim, so fill {P} first, because next turn the danger there is {C}.
@sky
You can claim {Seat} now, and hold for {Left}. Watch the sky over {P}, where an Iron Rain could fall next turn with a chance of {C}.
@raa
You can claim now. Hold {T} and {Need} provinces for {Left}.

[claim saving]
@any
# A claim only lacks influence
We hold {T}, {N} provinces and {S} standing. For a claim we only need {Price} more influence, and that is {Left} of saving.
A claim lacks nothing but {Price} influence. It takes {Left} to save that, so let every visit and every new law wait.
Everything for a claim is there, except {Price} influence. The others can see it as well, so spend nothing else in the next {Left}.
@proud
You could claim {Seat} already, if we had {Price} more influence. It is hard to be stopped by something so small, so save it.
@devoted
{Price} more influence, my liege, and you can claim {Seat}. I will not ask you for anything else until we have it.
@ruthless
We need {Price} more influence to claim {Seat}, and until then they can still stop us. So be quick, and be quiet.
@patient
For a claim we need {Price} more influence, which takes {Left}. Fill the garrisons in the meantime, because everybody will come.
@raa
Save {Price} influence. Then claim.

[claim missing]
@any
# Not yet
@rival
# {A} was first
{A} has claimed {Seat} already, and wins in {Left}. We break that claim first, and then we can speak about our own.
{A} needs {Left} more, and then there is nothing left to claim. Whatever we plan here has to wait until they are stopped.
@far
We still need {Lack}. That is too much for one turn, so let us take it one step at a time.
We are a long way from it, because we lack {Lack}. Take land first, and the rest comes with the victories.
@near
What we still need is {Lack}. That is close enough to be careful with everything that we have.
We only lack {Lack}. The others can count as well, so expect them to look at us from now on.
@reach
We still need {Lack}. The best land to take for it is {P}, where our chance is {C} this turn.

[claim early]
@any
# A claim would be too early
@late
# It is too late for a claim
A claim made now needs until turn {Turn}, and the match ends on turn {End}. Land and standing are worth more to us than a claim.
@throne fill
You could claim now, but {T} would fall next turn with a chance of {C}. Put more legions there first, and then claim.
@throne ground
If you claim now, {T} falls next turn with a chance of {C}. We have {Guard} there, and that is not enough, my liege.
@throne sky
You could claim now, but next turn an Iron Rain could take {T} from us with a chance of {C}. Beat the fleet above it first, or fill {it} until they think twice.
@spare
You could claim now, but we hold {N} provinces and need {Need}. If {P} falls next turn, the claim falls with it, and that chance is {C}.
@proud
You could claim now, but {P} could fall with a chance of {C}. A claim that fails costs up to {Shame} standing, and I will not watch them laugh.
@devoted
You could claim now, but {P} could fall with a chance of {C}. I want to see you in that seat for longer than one turn, my liege.
@ruthless ground
You could claim now, but {P} could fall with a chance of {C}. Break whoever stands next to it first, and then claim.
@beloved
You could claim now, but {P} could fall with a chance of {C}. Our truces protect us today, and a claim ends all of them.
@alone patient
You could claim now, but {P} could fall with a chance of {C}. The seat will still be there when our garrisons are full.
@sly fill
You could claim now, but every rival would get a just cause, and {P} could fall: {C}. One more turn of legions and forts is worth more.
@raa
Too early. {P} would fall with a chance of {C}.

[war likely]
@sure
# {A} may come for us
I expect a declaration of war from {A} within a few turns. They have {Host} on our border, and {P} is where I would begin in their place.
{A} is at peace with us, and I do not think that it will last. They have {Host} next door, and {P} is what they look at.
@maybe
# Keep an eye on {A}
I would not be surprised by a war with {A}. They have {Host} beside our land, and {P} is the gap that they can see.
{A} has {Host} next door, and no reason to love us. If they come, it will be through {P}.
@sure proud
{A} has {Host} next door, and will come for us soon if I can read people at all. I want them to find us awake.
@sure devoted
I expect {A} to come for us soon, my liege, and they have {Host} next door. I would rather be wrong with full garrisons.
@sure ruthless
{A} has {Host} next door, and will not stay at peace with us for long. Either we are ready first, or they are.
@sure beloved
{A} has {Host} next to our land, and everybody at court is suddenly polite about them. That usually means war.
@sure patient
{A} has {Host} next door, and I expect a war. There is time for a fort {at}, but not for two.
@sure sly
{A} has {Host} next door, and peace with us brings them little. In their place I would come through {P}, and soon.
@sure raa
{A} will come. {Host} next door, and {P} is the gap.
@maybe raa
{A} could come. {Host} next door, and {P} is the gap.
@maybe proud
{A} has {Host} next door, and smiles too much when we meet. I would not be surprised by a war.
@maybe devoted
{A} has {Host} next to our land, my liege. It may mean nothing, but I would sleep better with more legions in {P}.
@maybe ruthless
{A} has {Host} next door, and legions that stand still cost money. Sooner or later somebody uses them.
@maybe beloved
{A} has {Host} next door, and people in {P} have begun to pack. They may be wrong, but they have been right before.
@maybe patient
{A} has {Host} next door, and could turn on us within a few turns. Let us use the quiet to make {P} strong.

[land lost]
@any
# We lost {P}
@back
{A} holds {P} now, with {Guard} there. With what stands next door we could take {it} back with a chance of {C}.
{P} is lost, but {A} has only {Guard} there. We could have {it} back this turn with a chance of {C}.
@gone
{A} holds {P} now, with {Guard} there, and we cannot send enough against that today. Look at the land behind {it}, because that is the border now.
{P} is lost, and {A} keeps {Guard} there. We need more legions next door before we can ask for it back.
@bare
{A} holds {P} now, with {Guard} there. We could take {it} back with a chance of {C}, but not without leaving our own walls empty.
{P} is lost, and {A} has {Guard} there. Everything that we have next door would win it back with a chance of {C}, and then nobody would guard what is left.
{A} has {Guard} in {P}. Our chance to throw them out is {C} if every garrison next to {it} marches, so ask first who would march in behind us.
@bare ruthless
{A} has {Guard} in {P}. Send everything from next door, and the chance is {C}, but then do not look back at what stands open.
@bare patient
We could have {P} back with a chance of {C}, if we empty every garrison beside {it}. New legions first, my liege, and then the province.
@bare raa
{P} is lost, {Guard} there. With everything that we have beside {it}, {C}.
@coming
# We go back to {P}
Our legions march on {P} this turn, and their chance to take {it} back is {C}. {A} has had no time to settle there.
{A} holds {P} for now, with {Guard}. Our answer is on its way, with a chance of {C}.
@coming raa
{P} is lost, and we are on our way back. {C}.
@rebels
{P} belongs to the Rising now, with {Guard} behind its gates. In every province next to {it} the Rising grows faster from today.
@back feared
What we feared for {P} has happened, and {A} has {Guard} there. Do not mourn for {it}, because we could take {it} back this turn with a chance of {C}.
@bare feared
{P} has fallen after all, and {A} has {Guard} there. To win it back we would have to empty everything beside {it}, for a chance of {C}.
@gone feared
{P} has fallen after all, and {Guard} of {A} keep {it}. What matters now is that the next province does not go the same way.
@back proud
{A} sits in {P} with {Guard}, and thinks that it is over. We could take {it} back with a chance of {C}.
@back ruthless
{A} has {Guard} in {P}, and they are tired today. We take {it} back with a chance of {C}, and it will not get better.
@back raa
{P} is lost. We take {it} back with a chance of {C}.
@back devoted
We lost {P} to {A}, my liege. They have {Guard} there, and I have counted ours already: we could take {it} back with a chance of {C}.
@back beloved
{P} is in the hands of {A}, with {Guard} there. People there ask when we are coming back, and it could be this turn: {C}.
@back patient
{A} has {Guard} in {P}, and new masters are weakest on their first day. Our chance to take {it} back is {C}.
@back sly
{A} has put {Guard} into {P}, and some other place is thinner for it. We could have {it} back with a chance of {C}.
@gone
{P} is gone, and {A} has {Guard} there. Do not send good legions after lost ones today, and fill the provinces next door instead.
{A} has taken {P}, and {Guard} will not leave because we ask. First we close the border behind {it}, and then we talk about the way back.
@gone proud
{A} has {P} now, with {Guard}. I have written down the date, my liege, and I mean to show it to them when we return.
@gone devoted
{P} is lost, my liege, and with {Guard} there we cannot take {it} back today. Let us make sure that nothing else follows.
@gone ruthless
{A} has {Guard} in {P}. If we cannot take back what they took, let us take something that they left empty.
@gone beloved
{P} belongs to {A} now, with {Guard} there. Those who got out are in our streets tonight, and they will tell everybody how it was.
@gone patient
{P} is lost for now, and {A} has {Guard} there. That land will wait for us, but the provinces behind {it} may not.
@gone sly
{A} holds {P} with {Guard}. They had to take those legions from somewhere, and that is the place I am looking for.
@gone raa
{P} is lost, {Guard} there. Close the border behind {it}.
@gone feared
We could not save {P}, and {A} has {Guard} there. Let us use the legions that are left where they can still decide something.

[seat weak]
@any
# {T} could fall
{T} could fall this turn with a chance of {C}. We have {Guard} there, and no place on the map matters more.
{A} could take {T} this turn with a chance of {C}. Whoever holds it can claim {Seat}, so let it be us.
{Wars} stand around {T}, and together their chance is {C} this turn. Whoever holds it can claim {Seat}, so let it be us.
@raised
{New} will stand in {T} when the next turn begins. This turn it could still fall with a chance of {C}, and only legions that march today can change that.
Help is on its way to {T}: {New}, ready on the next turn. Today the chance that it falls is still {C}.
@raised raa
{New} in {T} next turn. Today it is still {C}.
@any
@claiming
# Our claim could fall
{T} could fall this turn with a chance of {C}, and our claim falls with it. Every legion that can reach it should go there.
If {A} takes {T}, our claim is over, and the chance of that is {C}. Nothing else is worth a legion this turn.
{Wars} can come for {T} this turn, and our claim ends there if they win. Together their chance is {C}.
@proud
{T} could fall with a chance of {C}. I did not come this far with you, my liege, to watch somebody else sit down there.
@devoted
{T} could fall with a chance of {C}, my liege. Put me on the wall if you must, but put legions there first.
@ruthless
{T} could fall with a chance of {C}. Empty the quiet borders, and fill that one.
@beloved
{T} could fall with a chance of {C}, and the whole Society will be watching. Let them see full walls.
@patient
{T} could fall with a chance of {C}. Whatever else we lose can wait until we win it back.
@raa
{T} could fall with a chance of {C}. Fill it.

[claim land]
@any
# Our claim could fall
Our claim needs {Need} provinces, and we hold {N}. {P} could fall with a chance of {C}, and the claim would fall with it.
We hold {N} provinces, and with one less our claim is over. The weakest is {P}, which could fall with a chance of {C}.
@raa
{N} provinces, and we need {Need}. {P} could fall with a chance of {C}.

[in hand]
@any
# {P} is in good hands
{P} could have fallen this turn. With your orders the chance is {C}, and I can sleep with that.
With your orders {P} falls only with a chance of {C}. That is better than it was.
@later
The legions for {P} are ordered. From next turn on, a war would bring them there a chance of {C}.
{P} gets its legions in time, as long as the peace holds this turn. After that the chance is {C}.

[strike]
@any
# Nobody works {at}
Nobody works {at} until {Until}. Relief or a crackdown ends the strike at once, and the province pays again.
@ruthless
{P} stands still until {Until}, and pays us nothing. A crackdown ends it this turn.
@beloved
{P} stands still until {Until}. Send relief, and they will go back to work before you ask them to.
@raa
No work {at} until {Until}. Send relief.

[uprising]
@held
# {P} held, this time
{P} held with {Guard}, and the anger there has not gone away. Relief now is cheaper than a second uprising.
@raid
# Raiders came to {P}
Raiders came for our stores {at}, where we have {Guard}. A larger garrison keeps them away.
@near
# The Rising is next door
The Rising holds {P} now, with {Guard}, right beside our land. In every province next to {it} the Rising grows faster from today.
@near raa
The Rising holds {P}. {Guard} there, and our land is next.

[bribed]
@any
# Somebody has paid {who}
Somebody has bribed {Who}, who has {L} loyalty now. Whoever paid once will pay again, so a reward would be well spent.
{who} took money from another House, and has {L} loyalty left. I could not learn whose money it was.
@caught
# {A} tried to buy {who}
We caught {A} with a bribe for {Who}, who has {L} loyalty now. Everybody has heard of it, and it costs them standing.
@caught peace
We caught {A} with a bribe for {Who}, who has {L} loyalty now. That is a just cause, so a war against them would cost us nothing.
@me
# Somebody tried to buy me
Somebody paid me, my liege, and I want you to hear it from me. I have {L} loyalty left, and I like that number no more than you do.
@proud
{Who} took a bribe, and has {L} loyalty left. Somebody out there thinks that our House is for sale.
@devoted
{Who} took a bribe, my liege, and has {L} loyalty left. A reward would remind them who their friends are.
@ruthless
{Who} took a bribe, and has {L} loyalty left. Reward them or replace them, but decide before they are asked again.
@beloved
{Who} took a bribe, and has {L} loyalty left. Reward them in public, and every corridor will know it by morning.
@patient
{Who} took a bribe, and has {L} loyalty left. Money buys a week, and a reward from you buys a year.
@sly
{Who} took a bribe, and has {L} loyalty left. It was clumsy work, and the next try will be better.
@raa
{Who} was bribed. {L} loyalty left.

[cool]
@any
# {who} gives no advice
[betrayal]
@any
# {who} may turn on us
{Who} has {L} loyalty, and below {Break} people go over to other Houses. It can happen on any turn, so reward them now.
@imperator
{Who} leads our legions with {L} loyalty left. If they go, half of our strongest garrison could go with them.
@heir
{Who} is your Heir, and has {L} loyalty left. If they turn on us they will do it in public, and it costs {Shame} standing.
@proud
{Who} has {L} loyalty left, and looks at the floor when I come in. I want that settled today, my liege.
@devoted
{Who} has {L} loyalty left, and could leave us on any turn. It hurts to say that about one of us, my liege.
@ruthless
{Who} has {L} loyalty left, and is looking for the door. Pay them tonight, or give that office to somebody else.
@beloved
{Who} has {L} loyalty left, and has stopped laughing at my jokes. Go to them with a present, my liege, before somebody else does.
@patient
{Who} has {L} loyalty left. Some things mend with time, but this one could break on any turn.
@sly
{Who} has {L} loyalty left. If I can see that, others have seen it too, and they pay well.
@raa
{Who} has {L} loyalty. They may leave us on any turn.

[world near]
@ours
# {A} needs {P}
{A} holds {N} of the {M} provinces of {W}, and the last one is {P}, which is ours. Expect them there.
{P} is all that keeps {A} from holding the whole of {W}, and we have {Guard} there. One more fort would not be wasted.
@theirs
# {A} wants all of {W}
{A} holds {N} of the {M} provinces of {W}, and only {P} is missing. A whole world makes them stronger everywhere.
@ours raa
{A} needs {P} for all of {W}. We have {Guard} there.
@ours
{A} lacks one province for the whole of {W}, and it is ours: {P}, with {Guard}. They know that as well as we do.
@theirs
{A} needs only {P} for the whole of {W}. Whoever helps {P} to stand is helping us as well.

[mood]
@striking
# Your {Colors} have had enough
Your {Colors} are on strike, with {L} loyalty, and we feel it in every province. A favor is the quickest cure.
@golds
# Your Golds hold back
Your Golds are not willing, with {L} loyalty, and without them there is no claim. A favor would mend that soonest.
@edge
# Your {Colors} are losing patience
Your {Colors} have {L} loyalty, and are one bad turn away from {Fall}. A favor now costs less than the trouble afterwards.
@edge ruthless
Your {Colors} have {L} loyalty, and are one bad turn away from {Fall}. Give them a favor, or give them a reason to be afraid.
@edge beloved
Your {Colors} have {L} loyalty, and are one bad turn away from {Fall}. People like to be asked, so ask them what they want.
@edge raa
Your {Colors} have {L} loyalty. Give them something.

[pay]
@any
# We cannot pay our legions
We will be {N} credits short when this turn ends. {Host} would go home without their pay, and your Grays will not forget it.
Our legions want their pay, and {N} credits are missing. Sell helium-3 or plan less, because {Host} would leave us.
@proud
{N} credits are missing for our legions this turn. I have lent money to people with better manners, but never to people with better walls.
@raa
{N} credits are missing. {Host} will go home.

[guard]
@ours
# The Praetorians look to {A}
The Praetorians look to {A}, who has {S} standing against our {N}. This turn they could open {T} to them, with a chance of {C}.
@waiting
# The Praetorians are unhappy
The Praetorians respect {A} more than us, with {S} standing against our {N}. In a claim, or in the last turns of the match, that could cost us {T}.
@heir
# The Praetorians look to us
The Praetorians have had enough of {A}, and look to us. This turn they could open {T}, with a chance of {C}.

[senate]
@behind
# The Senate leans to {A}
If the match ended today, the Senate would probably choose {A}. We have {N} points in all, and they have {M} before their Colors are even counted.
{A} has {M} points, and their Colors still come on top of that. We have {N} with everything, and only land can change it: a province is worth {Each}.
@close
# The Senate is undecided
{A} has {M} points before the Senate counts their Colors, and we have {N} with ours. That is about even, so one province could decide it.
@ahead
# The Senate leans to us
We have {N} points in the Senate, and {A} comes next with {M} before their Colors are counted. Now we only have to keep what we hold.
@behind raa
{A} has {M} points and more to come, and we have {N}. Take land.

[leader]
@any
# {A} outgrows us all
{A} holds {N} provinces, and nobody else has more than {M}. If they are not slowed down, nobody will be able to do it later.
@ruthless
{A} holds {N} provinces, and nobody else has more than {M}. A large House has long borders, so let us find the end of theirs.
@raa
{A} holds {N} provinces. Nobody else has more than {M}.

[docks]
@any
# Phobos is closed to us
The docks of Phobos are closed to us. We sell helium-3 for half its price now, and pay {N} credits for each that we buy.
@any
Phobos has closed its docks to us. Our helium-3 brings half its price now, and every one that we buy costs {N} credits.
@julii
The docks of Phobos are closed to us, and half the price of our helium-3 is gone with them. I take that personally, my liege.
@ruthless
Phobos is closed to us, and we sell for half the price. Make peace with whoever holds {it}, or take {it} from them.
@patient
Phobos is closed to us, and our helium-3 sells for half. Keep what we do not have to sell, because the docks open again with the peace.
@raa
No docks at Phobos. We sell for half.

[guest]
@killed
# {Who} is dead
{A} has killed {Who}, who was their guest and one of us. We are at war with them, and every other House has a just cause as well.
@escaped
# {Who} is gone
{Who} left our house by night, and our truce with {A} ends on turn {Turn} because of it. The insult gives us a just cause.
@escaped raa
{Who} ran from our table. The truce with {A} ends on turn {Turn}.

[feud]
@any
# There is blood between us and {A}
@peace
There is a blood feud between us and {A} now, who hold {N} provinces. From today both of us can declare war without shame.
@peace ruthless
There is a blood feud between us and {A}, who hold {N} provinces. A war costs neither of us standing now, so be the one who picks the day.
@peace patient
There is a blood feud between us and {A}, who hold {N} provinces. In peace a feud cools by itself, if we let it.
@peace raa
Blood feud with {A}. {N} provinces against us.
@war
There is a blood feud between us and {A} now, on top of the war. Even when a truce would help them, they may refuse it.
The war with {A} has turned into a blood feud. It will outlast the war, because blood is not forgotten when the treaties are signed.
@war raa
Blood feud with {A}, on top of the war. A truce will be harder now.
@truce
There is a blood feud between us and {A} now, and only the truce holds them back until {Until}. After that, do not expect them to wait.

[reform]
@any
# {A} makes a new law
{A} has proclaimed a reform: {Law}. That is number {N} for them, and the Senate counts each one.
@first
{A} has proclaimed a reform: {Law}. It is their first, and at the end every law is worth points in the Senate.
{A} has a law of their own now: {Law}. The earlier a House begins with that, the more it gets out of it.
@merit
{A} has proclaimed a reform: {Law}. Their troops fight 10% better from today, and {Host} of them are next door.
@quality
{A} has proclaimed a reform: {Law}. Whoever tries to bribe their people is found out more often now.
@any
{A} has a new law: {Law}. They have {N} of them now, and at the end each one is worth points in the Senate.
@raa
{A} has a new law: {Law}. Number {N}.

[last turn]
@any
# This is the last turn
This is the last turn, and a province is worth {N} points in the Senate. {P} falls with a chance of {C}, so send everything that can march.
The Senate counts when this turn ends, and {N} points for a province is a good price. Begin with {P}, where our chance is {C}.
@proud
The Senate counts when this turn ends, {N} points for each province. I want {P} on that list, and we have a chance of {C}.
@raa
The last turn, and {N} points for a province. Send everything.

[claim broken]
@any
# The claim of {A} has failed
The claim of {A} has collapsed, and it cost them standing. They still hold {N} provinces, so do not forget them yet.
@any
{A} no longer claims the seat, and the whole Society has seen it. They have {N} provinces left, and somebody to be angry with.
@ruthless
The claim of {A} is broken, and it cost them standing. They still hold {N} provinces, so this is the day to take more from them.
@raa
Their claim is gone. {N} provinces left.

[truce open]
@any
# {A} should sign a truce
If we offered {A} a truce, I expect them to accept. It would hold until {Until}, and asking costs {Price} influence.
{A} has {Host} at our border and would probably sign a truce until {Until}. Asking costs {Price} influence, and then those legions stay where they are.
@proud
{A} would probably sign a truce until {Until}, for {Price} influence. It is no shame to choose which war we want to win.
@ruthless
{A} would probably sign a truce until {Until}. It costs {Price} influence, and then we can finish somebody else.
@raa
{A} would sign until {Until}. {Price} influence.

[our truce]
@any
# Our truce with {A} holds
Our truce with {A} holds until {Until}. Until then the legions on that border can go where we need them.
@forever
Our truce with {A} holds until the match ends. The legions on that border can go where we need them.
@raa
Truce with {A} until {Until}. Use those legions elsewhere.
@proud
{A} has signed until {Until}. Let them have their rest, and let us make better use of ours.
@devoted
Our truce with {A} holds until {Until}, my liege. That is one border less to lie awake over.
@ruthless
We are done with {A} until {Until}. Those legions can hurt somebody else now.
@beloved
We have a truce with {A} until {Until}, and both sides are smiling. Let us move those legions while they do.
@patient
Our truce with {A} holds until {Until}. That is time to build, if we do not spend it on another war.

[neighbor]
@war
# {A} is at our border now
{A} holds {P} now, right beside {F}, and we are at war. From there they could take {F} with a chance of {C}.
@peace
# {A} is next door now
{A} holds {P} now, right beside {F}. We are at peace with them, and they have {Host} there.
@war
{A} took {P}, and now nothing stands between them and {F}. Their chance there is {C} this turn.
@war devoted
{A} is in {P} now, my liege, right beside {F}. The chance that {F} falls next is {C}, and I would not sleep on that.
@war ruthless
{A} has {Host} in {P}, next to {F}, with a chance of {C} there. They have only just arrived, and that is the best day to throw them out.
@war patient
{A} holds {P} now, next to {F}, and could go on with a chance of {C}. Put the walls where they will come next.
@war raa
{A} in {P}. {F} is next: {C}.
@quiet
# The war has a new border
{A} holds {P} now, right beside {F}, and we are at war. They have {Host} there, too few for {F} today, but one turn can change that.
The war has a new border: {A} took {P}, next to {F}. What they have there cannot hurt us yet.
@quiet raa
{A} in {P}, beside {F}. {Host}, and not enough yet.
@peace
{A} took {P}, and that makes them our neighbor at {F}. We are at peace, and they have {Host} there.
@peace proud
{A} has moved in next to {F}, with {Host} in {P}. Nobody asked us, but we are at peace, so I will be polite for now.
@peace devoted
{A} holds {P} now, my liege, next to {F}, with {Host}. We are at peace, and I will watch them all the same.
@peace ruthless
{A} holds {P} now, beside {F}, with {Host}. Peace with them is worth exactly as much as our garrison in {F}.
@peace beloved
We have new neighbors beside {F}: {A} holds {P}, with {Host}. We are at peace, and I would like to keep it that way.
@peace patient
{A} has {Host} in {P}, right beside {F}. We are at peace, and the best time to build walls is when nobody needs them.
@peace raa
{A} holds {P}, beside {F}, with {Host}. Peace, for now.

[lost to words]
@any
# {D} chose {A}
{D} has opened its gates to {A}. Our trust there had reached {N} of {Goal}, and it is worth nothing now.

[triumph]
@any
# {A} is celebrated
{A} has {S} standing after this Triumph, and a claim needs {Fame}. They hold {N} provinces, and I do not like that sum.
The crowds are cheering for {A}, who has {S} standing now. A claim needs {Fame}, and they hold {N} of the {Need} provinces.
@raa
{A}: {S} standing, {N} provinces. Watch them.

[world taken]
@any
# {A} holds all of {W}
{A} holds every province of {W} now. {Gift} One province taken from them there ends it.
@any
{W} belongs to {A} from end to end now. {Gift} Take one province there, and it is over.

[fallen]
@any
# {A} is no more
{A} has lost its last province. {N} great Houses are left, and we are one of them.
@any
{A} is gone from the map. That leaves {N} great Houses, and fewer places to hide behind.
@ruthless
{A} is finished. {N} great Houses are left, and every one of them has seen how quickly it goes.
@raa
{A} is gone. {N} Houses left.

[guard moved]
@any
# {A} has {T}
The Praetorians have opened {T} to {A}, who holds {N} provinces now. A claim needs {Need}, and from there they could make one.

[evasive]
@any
# Something was left unsaid
Something came up at the border, my liege. I am sure that somebody will mention it.
There was a matter for you today. It has slipped my mind, so look at the map yourself.
My report is late, my liege. So was your thanks for the last one.
@proud
I had a report for you. Then I remembered how you received the last one.
@devoted
I should tell you something today, my liege, and I find that I cannot. Ask me why.
@ruthless
There is news, and it is worth something. Others have offered more for it than you have.
@beloved
Everybody has been asking me about you, my liege. I did not know what to say, and I still do not.
@patient
There is something that you should know. It can wait, I think, and so can I.
""";

    // ------------------------------------------------------------ the bare facts

    const string Plain = """
[plain claim soon]
@any
{A} holds {N} provinces, {Sir}, and lacks {Lack} for a claim to {Seat}.
[plain claim made]
@any
{A} has claimed {Seat}, {Sir}. They win in {Left}.
@late
{A} has claimed {Seat}, {Sir}. The match ends before they can win.
[plain fleet]
@any
The fleet of {A} lies over {W}, {Sir}. We hold {Lands} there.
@war
An Iron Rain of {A} could take {P}, {Sir}. The chance is {C}.
@ground
The fleet of {A} lies over {W}, {Sir}. Their legions beside {P} have a chance of {C} without it.
[plain massed]
@any
{A} has {Host} beside {P}, {Sir}. We have {Guard} there.
@raised
{New} will stand in {P} next turn, {Sir}. This turn it could still fall with a chance of {C}.
@lost
{P} cannot be held this turn, {Sir}. The chance that it falls is {C}.
[plain truce over elsewhere]
@any
The truce between {A} and {D} ended on turn {Turn}, {Sir}.
@soon
The truce between {A} and {D} ends in {Left}, {Sir}.
[plain foes truce]
@any
{A} and {D} have a truce until {Until}, {Sir}.
[plain truce ends]
@any
Our truce with {A} ends in {Left}, {Sir}, on turn {Turn}.
[plain war on us]
@near
{A} has declared war on us, {Sir}. {P} could fall with a chance of {C}.
@sky
{A} has declared war on us, {Sir}. An Iron Rain could take {P}, with a chance of {C}.
@far
{A} has declared war on us, {Sir}. Their legions cannot reach our {Lands} this turn.
@safe
{A} has declared war on us, {Sir}. {P} is their best chance, with {C}.
@idle
{A} has declared war on us, {Sir}. They have {Host} at our border, and that is not enough to take anything this turn.
[plain war elsewhere]
@any
{A} has declared war on {D}, {Sir}: {N} provinces against {M}.
[plain courted]
@envoys
Another House is courting {D}, {Sir}. Our trust {at} is {N} of {Goal}.
[plain buyable]
@any
{Who} has {L} loyalty, {Sir}. Below {Break}, people begin to sell what they know.
[plain rising]
@any
The Rising {at} stands at {N}%, {Sir}. It can break out from {Hot}% on.
[plain weak]
@any
{P} has {Guard}, {Sir}. We could take {it} with a chance of {C}.
[plain claim now]
@any
Everything for a claim is there, {Sir}: {T}, {N} provinces and {S} standing.
[plain claim saving]
@any
A claim only lacks {Price} influence, {Sir}. That takes about {Left}.
[plain claim missing]
@any
A claim still needs {Lack}, {Sir}.
@rival
{A} has claimed {Seat}, {Sir}, and wins in {Left}.
[plain claim early]
@throne
A claim is possible, {Sir}. {T} would fall next turn with a chance of {C}.
@spare
A claim is possible, {Sir}, but {P} could fall with a chance of {C}. We hold {N} provinces and need {Need}.
@late
A claim would need until turn {Turn}, {Sir}. The match ends on turn {End}.
[plain war likely]
@any
{A} has {Host} next to our land, {Sir}. We are at peace with them, and I can only guess for how long.
[plain land lost]
@any
{A} holds {P} now, {Sir}, with {Guard}.
@rebels
The Rising holds {P} now, {Sir}, with {Guard}.
@coming
Our legions march on {P} this turn, {Sir}. Their chance to take it back is {C}.
[plain seat weak]
@any
{T} could fall with a chance of {C}, {Sir}. We have {Guard} there.
@raised
{New} will stand in {T} next turn, {Sir}. This turn it could still fall with a chance of {C}.
[plain claim land]
@any
We hold {N} provinces, {Sir}, and the claim needs {Need}. {P} could fall with a chance of {C}.
[plain in hand]
@any
With your orders {P} falls with a chance of {C}, {Sir}.
[plain strike]
@any
Nobody works {at} until {Until}, {Sir}.
[plain uprising]
@held
There was an uprising {at}, {Sir}. The garrison held, with {Guard} left.
@raid
Raiders have plundered our stores {at}, {Sir}.
@near
The Rising holds {P} now, {Sir}. That is next to our land.
[plain bribed]
@any
Somebody has bribed {Who}, {Sir}. They have {L} loyalty left.
@caught
{A} was caught with a bribe for {Who}, {Sir}. They have {L} loyalty.
[plain cool]
@any
You have {L} of my loyalty, {Sir}, and for that you get facts. Advice begins at {Frank}, and a reward would bring me to {N}.
I have {L} loyalty left, {Sir}, and give no advice below {Frank}. A reward would bring it to {N}.
[plain betrayal]
@any
{Who} has {L} loyalty, {Sir}. Below {Break}, people go over to other Houses.
[plain world near]
@any
{A} holds {N} of the {M} provinces of {W}, {Sir}. Only {P} is missing.
[plain mood]
@striking
Your {Colors} are on strike, {Sir}. They have {L} loyalty.
@golds
Your Golds are not willing, {Sir}. They have {L} loyalty.
@edge
Your {Colors} have {L} loyalty, {Sir}. One bad turn more could mean {Fall}.
[plain pay]
@any
We will be {N} credits short when this turn ends, {Sir}. {Host} would leave.
[plain guard]
@ours
The Praetorians could open {T} to {A} this turn, {Sir}, with a chance of {C}.
@waiting
The Praetorians respect {A} more than us, {Sir}: {S} standing against {N}.
@heir
The Praetorians could open {T} to us this turn, {Sir}, with a chance of {C}.
[plain senate]
@any
In the Senate {A} has {M} points without their Colors, {Sir}. We have {N} with ours.
[plain leader]
@any
{A} holds {N} provinces, {Sir}. Nobody else has more than {M}.
[plain docks]
@any
The docks of Phobos are closed to us, {Sir}. We sell helium-3 for half its price.
[plain guest]
@killed
{A} has killed {Who}, who was their guest, {Sir}. We are at war with them.
@escaped
{Who} has left our house by night, {Sir}. The truce with {A} ends on turn {Turn}.
[plain feud]
@any
There is a blood feud between us and {A}, {Sir}. Both sides have a just cause.
[plain reform]
@any
{A} has proclaimed a reform, {Sir}: {Law}.
[plain last turn]
@any
This is the last turn, {Sir}. We could take {P} with a chance of {C}.
[plain claim broken]
@any
The claim of {A} has collapsed, {Sir}.
[plain truce open]
@any
{A} would probably sign a truce until {Until}, {Sir}. It costs {Price} influence to ask.
[plain our truce]
@any
Our truce with {A} holds until {Until}, {Sir}.
@forever
Our truce with {A} holds until the match ends, {Sir}.
[plain neighbor]
@any
{A} holds {P} now, {Sir}. That is next to {F}.
@quiet
{A} holds {P} now, {Sir}, with {Host}. That is next to {F}, and we are at war.
[plain lost to words]
@any
{D} has joined {A}, {Sir}. We had {N} of {Goal} trust there.
[plain triumph]
@any
{A} has {S} standing after this Triumph, {Sir}. They hold {N} provinces.
[plain world taken]
@any
{A} holds every province of {W} now, {Sir}.
[plain fallen]
@any
{A} has fallen, {Sir}. {N} great Houses are left.
[plain guard moved]
@any
The Praetorians have opened {T} to {A}, {Sir}.
[plain council place]
@any
You hold {N} provinces and {S} standing. {A} holds {M} provinces.
@claiming
Your claim needs {Left} more, with {T} and {Need} provinces. You hold {N}.
@late
You hold {N} provinces and {S} standing. The match ends on turn {End}, and that leaves {Left}.
[plain council danger]
@claim
{A} has claimed {Seat} and wins in {Left}.
@several
{Wars} together could take {P} with a chance of {C}.
@land
{A} could take {P} with a chance of {C}.
@sky
An Iron Rain of {A} could take {P} with a chance of {C}.
@storm
Several enemies together could take {P} with a chance of {C}, if an Iron Rain falls as well.
@truce
No enemy is strong enough to take anything from us this turn. The truce with {A} ends in {Left}.
@peace
No enemy is strong enough to take anything from us this turn. {A} is at peace with us, and could take {P} with a chance of {C}.
@none
No enemy is strong enough to take anything from us this turn.
@none far
No enemy can reach us this turn.
[plain council home]
@strike
Your {Colors} are on strike.
@slow
Your {Colors} are slowing down, with {L} loyalty.
@golds
Your Golds are not willing, and a claim needs them to be.
@rising
The Rising {at} stands at {N}%. It can break out from {Hot}% on.
@circle
{Who}, your {Office}, has {L} loyalty. Below {Break} they may leave.
@self
My own loyalty stands at {L}. Below {Break} I may leave.
@fuel
The House has {N} helium-3.
@rich
The House has {N} credits that nobody uses.
@open
At home not everything is quiet. It stands among the open matters.
@calm
At home everything is quiet.
[plain rival]
@any
{A} has {N} provinces and {S} standing.
@truce
{A} has {N} provinces. The truce with them holds until {Until}.
@war
{A} has {N} provinces, and is at war with us.
@feud
{A} has {N} provinces, and there is a blood feud between us.
@late
{A} has claimed {Seat}, and the match ends before they can win.
[plain before war]
@any
This is war with {A}, {Sir}. Their legions can come from next turn on.
@claim
{A} wins in {Left}, {Sir}. A war against them has a just cause and costs nothing.
@far
We share no border with {A}, {Sir}. This war would win nothing yet.
@open
{A} could take {F} from next turn on, {Sir}, with a chance of {B}.
@greed
There is no just cause, {Sir}. This costs {Price} influence and {Shame} standing.
[plain before breaking]
@any
We swore a truce with {A} until {Until}, {Sir}. Breaking it costs {Shame} standing.
[plain before truce]
@human
It costs {Price} influence to ask, {Sir}. Nobody can say what they will answer.
@closed
{A} should refuse, {Sir}. The {Price} influence would then be gone.
@doubtful
{A} will probably refuse, {Sir}. It costs {Price} influence to ask.
@open
{A} could agree or refuse, {Sir}. It would hold until {Until}.
@eager
{A} should agree, {Sir}, until {Until}.
[plain before bribe]
@any
We would be found out with a chance of {C}, {Sir}.
[plain before reform]
@hurt
Your {Colors} stand at {L} and lose {N}, {Sir}. Then they slow down.
@late
It counts {Each} points in the Senate, {Sir}. For anything else it comes late.
@cure
Your {Colors} stand at {L} and gain {N}, {Sir}.
@early
There are {Left} left to use it, {Sir}. Your {Colors} gain {N}.
[plain before guest]
@any
{Who} would live with {A} until {Until}, {Sir}.
@doubtful
{A} will probably refuse, {Sir}.
[plain before duel]
@any
{who} wins with a chance of {C}, {Sir}.
[plain before march]
@any
That leaves {Guard} in {P}, {Sir}. It could then fall with a chance of {C}.
[plain empty]
@any
Your House has no Politico, {Sir}. I can tell you what everybody knows, and no more than that.
[plain away]
@any
Your Politico lives with {A} until {Until}, {Sir}. Until then you will have to make do with me.
""";

    // ------------------------------------------------------------ the council, and why a proposal is worth it

    const string Table = """
[council open]
@augustus
Here is where we stand, my liege, and here is how far it still is to {Seat}.
@bellona
I will be brief, my liege. Here is who stands against us, and where to hit them.
@julii
Here is what we own, what we owe, and what our neighbors would pay to know.
@lune
You asked for counsel, my liege, and it is prepared. The order of the points is the order of their weight.
@telemanus
Sit down with me, my liege. It is easier to hear the truth from a friend.
@raa
Three things, then what I would do.
@low
You asked, so I will answer. These are the facts.
@augustus
You asked what I would do, my liege. First what is true, and then what is useful.
Sit down, my liege. Some of this you will not like, and all of it can be changed.
@bellona
Good, you ask before the battle and not after it. This is what I see, my liege.
No long speeches, my liege. These are the borders, and these are the people behind them.
@julii
Everything has a price, my liege, and here is the list for this turn.
I have gone through the books and the borders. One of them always looks better than the other.
@lune
I have written it down for you, my liege, and crossed out everything that was only a rumor.
There is an order in these things, my liege, and I have tried to keep to it.
@telemanus
It is good that you came, my liege. I would have knocked on your door tonight.
You know that I say what I think, my liege. Here it is.
@raa
This is how it stands.
Short, because the turn is short.
@any
I have put the most important things first, my liege. Stop me when you have heard enough.
This is what I know today. What I only suspect, I will call a suspicion.
You will find nothing here that the others do not know about us as well. So let us be quicker than they are.
Here is the turn as I see it, my liege, without decoration.
@proud
I have prepared this myself, my liege, because nobody else would have done it properly.
Our House deserves better news, and with a little work it will have some. Here is where we begin.
Ask me anything, my liege. I have answers, and some of them are even pleasant.
Let others guess. We have numbers, and I have checked them.
@devoted
I have been awake since early, my liege, so that you need not be. This is what I found.
You look tired, my liege. I will keep to what matters.
Whatever you decide, I will stand behind it. But listen to this first.
I would not trouble you with this if it did not matter to us.
@ruthless
We have a few friends, a few enemies, and too few dead ones. Here is the list.
Everybody at this table wants something from us. Let us see who we can afford to refuse.
I do not care who likes us this turn, my liege. I care who can hurt us, and how we hurt them first.
Somebody will lose land this turn. Here is how we see to it that it is not us.
@beloved
Good to see you, my liege. Half the court has asked me what you are planning, and I told each of them something else.
I have talked to everybody and believed almost nobody. This is what was left.
People talk to me, my liege, mostly without noticing it. Here is what they said.
Come in and close the door. What follows is not for the corridor.
@patient
Nothing here has to be decided in a hurry, my liege. But some of it has to be decided.
I have let the news lie for a day, and some of it went bad. The rest is here.
Take your time with this, my liege. The others will not, and that is their mistake.
Step by step, my liege. The first step is to see where we stand.
@sly
I know more than I can prove, my liege. Below is only what I can prove.
There are three versions of this turn going around at court. Mine is the one that fits the numbers.
@augustus
We are on our way up, my liege, and that is when people begin to push. Here is who pushes.
@bellona
I would rather have said this over drawn blades than over paper, my liege. But paper is faster.
@julii
Nothing on this list is free, my liege, but some of it is cheap. I have marked that in my mind.
@lune
Allow me to begin with what is certain, my liege. It is less than one would wish.
@telemanus
I have brought bread, my liege, because this may take a while. The bad news comes first.
@raa
Hear it, then decide.

[council place]
@even
You hold {N} provinces and {S} standing, and {A} has just as many. The first who takes one more will be the House to beat.
We have {N} provinces, and so has {A}. As long as it stays like that, small things decide, and we should do them first.
@first
You hold {N} provinces and {S} standing, and nobody has more land. That makes us the House to beat.
@close
You hold {N} provinces and {S} standing, and a claim needs {Need} and {Fame}. What is missing is {Lack}.
@behind
You hold {N} provinces, and {A} holds {M}. We must grow, or make sure that they do not.
@small
You hold {N} provinces, and that is less than anybody else. Keep what we have, and take only what is certain.
@claiming
Your claim stands, and needs {Left} more. We have {N} provinces and must keep {Need}, and {T} is one of them.
@late
The match ends on turn {End}, and that leaves {Left}. The Senate will count land, whole worlds and standing.
@first
Nobody has more land than you: {N} provinces, and {S} standing with them. Everybody else is counting how to change that.
@close
A claim needs {Need} provinces and {Fame} standing, and you have {N} and {S}. What we still lack is {Lack}.
@behind
{A} has {M} provinces and you have {N}, with {S} standing. Waiting will not close that gap.
@small
With {N} provinces and {S} standing we are the smallest House at the table. It has one good side: nobody is afraid of us yet.
@claiming
You have claimed {Seat}, and it is yours in {Left}. Until then we must keep {T} and {Need} provinces, and we have {N}.
@late
The match ends on turn {End}, and that leaves {Left}. We have {N} provinces and {S} standing, and land now counts for more than plans.
@first
{N} provinces are ours, and {S} standing. We lead, so everybody else has a reason to agree against us.
@behind
We have {N} provinces against the {M} of {A}. Every turn on which neither number changes is a turn for them.
The largest House is {A}, with {M} provinces to our {N}. We need not pass them today, but we have to come closer.
@small
Nobody holds less land than we do: {N} provinces. Take one that is badly guarded, and the others will have to count again.
@even
{N} provinces for us, and {N} for {A}. I do not like a draw, my liege.

[council danger]
@claim
{A} wins in {Left}. Everything else on this page comes after that.
@several
The weakest place we have is {P}. {Wars} stand at its borders, and together they could take {it} with a chance of {C}.
Look at {P} first. No enemy is strong enough for {it} alone, but {Wars} together have a chance of {C} this turn.
@land
The weakest place we have is {P}: {A} could take {it} with a chance of {C}.
@sky
An Iron Rain of {A} could take {P} with a chance of {C}. We have {Guard} there.
@truce far
Nobody we are at war with can reach us this turn. Our truce with {A} ends in {Left}, and that is the next date to watch.
@peace far
No enemy can reach us this turn, but {A} stands beside {P} with only a peace between us. If they declare war, the province falls with a chance of {C}.
@none far
Nobody we are at war with can reach us this turn. That is worth more than a victory, so let us use it.
@truce
Our enemies are too weak this turn to take anything from us. Our truce with {A} ends in {Left}, and that is the next date to watch.
@peace
No enemy is strong enough to take anything from us this turn. But {A} stands beside {P} in peace, and would have a chance of {C} without it.
@none
Our enemies are at the gates, and none of them is strong enough to come in this turn. Let us keep it like that.
@land
Look at {P} first. {A} could take {it} this turn with a chance of {C}.
@sky
The danger comes from above: {A} could take {P} in an Iron Rain, with a chance of {C}. We have {Guard} there.
@storm
Several of our enemies could come for {P} at once, and an Iron Rain could fall with them. Together their chance is {C} this turn, and we have {Guard} there.
No single enemy worries me about {P}, but legions and fleets together do. If they all come this turn, {it} falls with a chance of {C}.
@truce
I see nobody who could hurt us much this turn. The truce with {A} runs out in {Left}, so that is the border to think about.
@peace
Our enemies have no good chance anywhere this turn. The one I watch is {A}: we are at peace, but they could take {P} with a chance of {C} if that ended.
@none far
No enemy of ours can reach us this turn. That makes it a good turn to build, or to be bold.
@none
Whoever attacks us this turn will probably regret it, because every garrison of ours is strong enough. That makes it a good turn to be bold.
@land
If I were {A}, I would come for {P} this turn. They would have a chance of {C}.
The place that I cannot stop looking at is {P}. {A} stands next to it, with a chance of {C}.
@land proud
{A} could take {P} this turn with a chance of {C}, and they know it. I want them to be wrong about that.
@land devoted
I worry most about {P}, my liege. {A} could take {it} this turn with a chance of {C}.
@land ruthless
{P} is our soft spot, and {A} has a chance of {C} there. Harden it, or strike before they do.
@land patient
{P} is where they will try, if {A} tries anything: {C}. Everything else on our borders can wait.
@land beloved
People in {P} ask every traveler for news of {A}. They are right to ask, because the chance that it falls is {C}.
@land raa
{P} is the weak place. {A}: {C}.
@several
{Wars} are close enough to {P} to come this turn. One of them would fail, but all of them together have a chance of {C}.
@sky
Look up before you look at the borders. {A} could let an Iron Rain fall on {P}, and it would succeed with a chance of {C}.
@peace
Nobody who is at war with us has a good chance this turn. Peace is thinner, because {A} beside {P} could do it with a chance of {C}.
@peace proud
Our enemies cannot do much this turn. {A} could, in {P}, with a chance of {C}, and is polite enough to keep the peace for now.
@truce
This turn our garrisons are strong enough for everybody who wants to fight us. In {Left} the truce with {A} ends, and then we count again.
@none
I have gone along every border, and no garrison of ours is in real danger this turn.
Our walls are strong enough this turn, from one end of our land to the other. Look at what you want to take, and not at what you could lose.
@none far
Between us and our enemies there is somebody else, or nothing at all. Nobody can attack us this turn.

[council wait]
@calm
Keep what we have this turn. Nothing that I can see is worth its price, and our influence will be worth more on the next one.
Use this turn for what you want, because nothing is pressing. That does not happen often.
@calm ruthless
I have nothing for you this turn. Build, and let the others make a mistake.
@calm patient
Nothing, my liege. A quiet turn is not a lost one.
@crisis
I see no way for us to break that claim this turn. The others lose as much by it as we do, so leave them free to try.
Nothing that we have this turn stops {A}. Send everything to their border, my liege, so that we can strike on the next one.
@saving
Nothing that costs influence, my liege. What we have is for the claim, and everything else can wait until it is made.
Keep the garrisons full and the influence together. The next thing that I want to see you do is claim {Seat}.
@calm raa
Nothing this turn. Wait.
@open
I have no order for you that would settle what is open. Keep it in mind, and keep something back for the next turn.
What is open this turn cannot be mended with an order that we can pay. Let us see what the next turn leaves us.
@open ruthless
I know no order for what worries me today. So hold on to your legions, and strike when they make the first mistake.
@open patient
Against what is open I have nothing this turn. Some things have to come closer before one can reach them.
@open raa
No order helps this turn. Hold.
@calm
I have no proposal this turn that is better than your own ideas. Everything that I watch is where it should be.
The map gives us nothing for free this turn, and it asks nothing of us. Save, or build.
@calm proud
Nothing this turn is worth our attention, my liege. Let them wonder why we are so quiet.
I could invent something for you to do. It would be beneath both of us.
@calm devoted
There is nothing that you have to do for me this turn, my liege. Rest, if you remember how that works.
All is as well as I can make it, my liege. If you have a wish of your own, this is the turn for it.
@calm ruthless
Nobody is weak enough this turn, and nobody is strong enough. So raise legions, because one of the two will change.
@calm beloved
No enemy, no strike and no scandal today. Show yourself in the streets, because people like a quiet turn to have a face.
Nothing today, my liege. I will tell everybody that you are planning something.
@calm patient
I have nothing for you, and I am glad of it. Most matches are lost on turns when somebody had to do something.
Let this turn pass, my liege. What we have is growing without us.
@calm sly
Nothing that I would put in writing. Keep your influence, because somebody will need to be surprised soon.
@step
The next province that we could take is {P}, with {Guard}. It needs {N} more beside it than we can spare today, so save for them.
Nothing is ripe today, but {P} will be. It has {Guard}, and we are {N} short of a good chance.
I look at {P} when I think of the next step, and we lack {N} for it. Raise them over the next turns, and keep the helium-3 for the march.
@step ruthless
{P} is next, with {Guard}. We are {N} short, so every credit that lies still is a day longer for them.
@step patient
We shall take {P}, my liege, and not today. It has {Guard}, and we need {N} more beside it first.
@step raa
{P} next. {N} more first.

[council home]
@strike
Your {Colors} are on strike, and we feel it in every province. A favor is the quickest cure.
@slow
Your {Colors} are slowing down, with {L} loyalty. One favor now saves us a strike later.
@golds
Your Golds are not willing, and without them there is no claim. A favor to them would mend it soonest.
@rising
The Rising {at} stands at {N}%. From {Hot}% on it can break out on any turn.
@circle
{Who}, your {Office}, has {L} loyalty. Below {Break} they may go over to another House.
@fuel
We have {N} helium-3, and no attack can leave without it. Mines pay for themselves, and Luna sells it at a price.
@rich
We have {N} credits that do nothing. Mines, markets and legions all work harder than a full treasury.
@calm
At home everything is quiet: every Color works, and your circle is with you. Let us keep it so.
@strike
The {Colors} have stopped working for us. Do them a favor, before the others see that it works.
@slow
Your {Colors} stand at {L} loyalty, and no longer give us everything. A favor now is cheaper than a strike later.
@golds
Your Golds are holding back, and a claim needs them. Win them over first, with a favor or with fear.
@rising
Keep an eye on the Rising {at}: it stands at {N}%, and from {Hot}% on it can break out.
@circle
{Who} is not happy as your {Office}, with {L} loyalty. Below {Break}, people begin to listen to other Houses.
@fuel
Our tanks are almost empty: {N} helium-3. No attack leaves without it, so look at the mines, or buy some.
@rich
There are {N} credits in the treasury, and they earn nothing there. Build something, or raise legions.
@calm
Nothing at home needs you this turn. The Colors work, and nobody in your circle is looking at the door.
@open
At home there is something that needs you, and I have put it with the open matters. Everything else there can wait.
Not everybody in this House is content today, and the open matters say who. The rest of it is quiet.
At home I would settle first what stands among the open matters. Nothing else there is urgent.
@calm
The House is quiet, my liege. Nobody has asked me for anything since yesterday, and I have begun to miss it.
Your people work, your circle is loyal, and the books are in order. I have nothing to add about home.
@rich
{N} credits lie in our vaults, and no war was ever won in there. Mines and markets pay us back, and legions keep what we have.
@fuel
With {N} helium-3 we can defend ourselves, but we can hardly attack anybody. A mine would change that, or the market on Luna.

[rival augustus]
@any
{A} has {N} provinces and wants to rise fast. Expect new laws, bribes, and an attack on whoever looks weakest.
@truce
{A} is bound to us until {Until}. They break their word when a truce stops being useful, so keep that border full.
@war
{A} is at war with us, with {N} provinces behind them. They will look for our emptiest garrison, so let us not have one.
@feud
There is a blood feud between us and {A}, and they have {N} provinces. They will come sooner than their interest tells them to.
[rival bellona]
@any
{A} has {N} provinces and likes to strike first. Give them a full garrison to look at, and they will look elsewhere.
@truce
{A} is bound to us until {Until}. They may not wait for that day, so let us be ready before it.
@war
{A} is at war with us, with {N} provinces behind them. They attack early and often, so walls will serve us better than words.
@feud
There is a blood feud between us and {A}. Expect challenges as well as legions, and keep our best blade rested.
[rival julii]
@any
{A} has {N} provinces and would rather buy than fight. Watch your inner circle more than your border.
@truce
{A} is bound to us until {Until}. Peace pays them well, so they may be glad to keep it.
@war
{A} is at war with us, with {N} provinces behind them. War costs them money every turn, and an offer of a truce may be welcome.
@feud
There is a blood feud between us and {A}. They will pay others to hurt us first, so look at who is unhappy at our table.
[rival lune]
@any
{A} has {N} provinces and wins land with words. Court the minor Houses near them before they do.
@truce
{A} is bound to us until {Until}. They care for their good name, and a truce is part of it.
@war
{A} is at war with us, with {N} provinces behind them. They fight when they must, but their envoys are never at rest.
@feud
There is a blood feud between us and {A}. They will be polite about it, and that is the only thing that will be.
[rival telemanus]
@any
{A} has {N} provinces and guards them well. They keep their word, so a fair truce with them is worth asking for.
@truce
{A} is bound to us until {Until}. They do not break their word, so use those legions elsewhere until then.
@war
{A} is at war with us, with {N} provinces behind them. Do not waste bribes on them, because they catch almost everybody who tries.
@feud
There is a blood feud between us and {A}. They are slow to hate, and just as slow to stop.
[rival raa]
@any
{A} has {N} provinces and all the time in the world. They build, and wait for others to tire, so do not get tired near them.
@truce
{A} is bound to us until {Until}. They keep a truce, and never forget a broken one.
@war
{A} is at war with us, with {N} provinces behind them. Their walls are strong, so make them come to us.
@feud
There is a blood feud between us and {A}. They will not hurry, and they will not forget.
[rival now]
@war busy
{A} is at war with us and with {D}. They have {N} provinces to guard, and they cannot be everywhere.
{A} has {N} provinces and more than one war, because {D} is after them as well. That is the time to press them, or to offer peace.
@war soft
{A} has {N} provinces, and is at war with us. The weakest of those that we can reach is {P}, where our chance is {C}.
@war massed
{A} is at war with us and has {Host} at our border, more than we have on our side. Expect their next attack from there.
@war
{A} is at war with us, with {N} provinces and {S} standing. It will go on until one of us offers a truce.
@war far
{A} is at war with us, but no land of theirs touches ours. Until that changes, this war costs both of us little.
@truce busy
{A} has a truce with us until {Until}, and a war with {D}. While both last, they have no time for us.
@truce massed
{A} has a truce with us until {Until}, and still keeps {Host} at our border. I would like to know what those are waiting for.
@truce
{A} has {N} provinces and {S} standing. Our truce holds until {Until}, so they can wait for another day.
@peace busy
{A} has {N} provinces and a war with {D}. While that lasts, they will hardly want one with us.
@peace massed
{A} has {Host} at our border, more than we have there, and only peace holds them back. Keep that border filled.
@peace soft
{A} has {N} provinces and a weak spot next to us: {P}, where our chance would be {C}. We would have to declare war first.
@peace near
{A} has {N} provinces and {S} standing. There is only peace between us, and either side can end it on any turn.
@peace far
{A} has {N} provinces and {S} standing, and none of that land touches ours. They matter for the Senate, and not yet for our walls.
@war near raa
{A}: {N} provinces, at war with us. {Host} at our border.
@peace near raa
{A}: {N} provinces, {S} standing. Peace, as long as it suits both.
@war soft
Of all the land of {A} that lies next to ours, {P} is the softest. Our chance there is {C}.
{A} is at war with us, with {N} provinces behind them. If we go for one of these, {P} is the one: {C}.
@war massed
{A} has {Host} along our border, and we have fewer there. That is no parade.
@war
Our war with {A} goes on. They have {N} provinces and {S} standing, and neither of us looks tired of it.
{A} has {N} provinces and {S} standing, and every one of their captains knows the way to us.
@truce
Until {Until} there is a truce with {A}. They have {N} provinces and {S} standing, and time to grow.
@peace soft
{A} has left {P} thin, right beside us. It would take a declaration of war, and then our chance would be {C}.
@peace near
We have a border and a peace with {A}, and nothing that is written down. They have {N} provinces and {S} standing.
{A} lives next door, with {N} provinces and {S} standing. As long as others worry them more than we do, it will stay quiet.
@peace far
{A} is far from our borders, with {N} provinces and {S} standing. What they do there reaches us only through the Senate.
There is a lot of land between us and {A}. They have {N} provinces and {S} standing, so count them and do not fear them.
[rival human]
@any
{A} has {N} provinces and {S} standing. A person leads them, so watch what they do and trust nothing that I guess.
[rival claim]
@any
{A} has claimed {Seat} and wins in {Left}. They will now guard {T} above everything else.
[rival soon]
@any
{A} has {N} provinces and lacks {Lack} for a claim. Whatever they do next will be about that.
@any
{A} could claim {Seat} soon. They have {N} provinces, and lack only {Lack}.
Watch {A}. With {N} provinces, all that stands between them and a claim is {Lack}.

[heeded]
@any
You took my advice last turn, and {P} is ours. I will try not to mention it too often.
@beloved
You took my advice last turn, and {P} is ours. Let us say in public that it was your idea.
@raa
{P} is ours. Good.
@any
{P} is ours, as we had planned it. I like it when we agree, my liege.
@proud
{P} is ours. I said that it could be done, my liege, and I was even modest about it.
@ruthless
{P} is ours. They will be more careful now, so let us be quicker.

[why raise]
@war
New legions are ready when the next turn begins. With {Host} more, the chance that {P} falls goes from {B} to {C}.
Raise them where they are needed, my liege: {Host} more in {P}. From next turn on that makes it {C} instead of {B}.
@war alone
There is nobody next door whom we could send to {P}, so raise them there. With {Host} more it is {C} instead of {B}, from next turn on.
@war few
What we could send to {P} from next door is not enough. With {Host} raised there it is {C} instead of {B}, from next turn on.
@war needed
The legions next to {P} are needed where they are, so raise them there. With {Host} more it is {C} instead of {B}, from next turn on.
@peace
If {A} came for {P}, their chance would be {B}. With {Host} more, ready next turn, it is {C}.
Peace with {A} gives no warning when it ends, and new legions need a turn. With {Host} more in {P}, their chance falls from {B} to {C}.
@war raa
{Host} more in {P}, ready next turn. From {B} to {C}.
@peace raa
{Host} more in {P}, before {A} comes. From {B} to {C}.

[why cover]
@any
{P} could fall this turn with a chance of {B}. With {Host} more it is {C}.
Today {P} would fall with a chance of {B}, and this brings it down to {C}. What we send is not needed where it stands.
@claiming
If {P} falls, the claim falls with it. This takes the chance of that from {B} to {C}.
@next
The turn after a claim, {P} would fall with a chance of {B}. With {Host} more it is {C}.
@raa
{P}: {B} today, {C} with {Host} more.
@any
{P} stands at {B} today, and that is too much. With {Host} from next door it is {C}.
If they come for {P} today, it falls with a chance of {B}. This makes it {C}, and no other border of ours opens for it.
@devoted
Let me send {Host} to {P}, my liege. The chance to lose {it} goes from {B} to {C}.
@ruthless
At {B}, {P} is a gift to them. With {Host} more it is {C}.
@patient
Legions do more good behind walls than on the road. With {Host} more, {P} goes from {B} to {C}.

[why muster]
@any
{P} has {Guard}, too many for what we can spare today. With {Host} more, our chance next turn is {C}, if they raise none themselves.
Raise them now, and march next turn. Against {Guard} in {P} our chance would then be {C}.
{P} is the next province for us, with {Guard}. Raise {Host} now, and if nothing changes there, our chance next turn is {C}.
@ruthless
{P} has {Guard}. Give me {Host} more and one turn, and if they sleep that long, we take {it} with a chance of {C}.
@patient
Today {P} would cost us too much, with {Guard} there. With {Host} more our chance next turn would be {C}, and we can still change our mind.
@raa
{Host} more, and next turn it would be {C} for {P}.

[why strike]
@gamble
{P} has {Guard}, and our chance is {C}. They could still bring in enough to stop us, but four times out of five nobody comes in time.
Our chance is {C} against {Guard}. They have enough next door to stop us, but they would have to guess where we are going.
Against {Guard} our chance is {C}. If everybody next door runs to help we lose, and that happens about one time in five.
@gamble ruthless
{Guard} in {P}, and {C} for us. They could still fill it in time, so do not let anybody hear of it.
@gamble patient
{P} is ours with a chance of {C}, unless they bring in all that stands next door. I would go, but not with our last legions.
@gamble raa
{C}, unless help comes.
@help
{P} has {Guard}, and our chance is {C}. If they bring in more before we arrive, it is {L}.
Our chance is {C} against {Guard}. It would be {L} if all their neighbors ran to help, and they do not know that we are coming.
As it stands we take {P} with a chance of {C}. They could send help in time, and even then it would be {L}.
@help ruthless
{Guard} in {P}, and {C} for us. With all the help that they could get it is {L}, so do not let them hear of it.
@help patient
{P} is ours with a chance of {C}, or {L} if they bring in everything that is near. I would still go.
@help raa
{C}, or {L} if help comes.
@any
{P} has {Guard}, and we take {it} with a chance of {C}. No garrison of ours is left empty for it.
Our chance is {C}, against {Guard}. Everything that must stay at home stays at home.
@proud
{P} has {Guard}, and it offends me to see {it} so badly kept. We take {it} with a chance of {C}.
@devoted
I have counted twice, my liege: {Guard} there, and a chance of {C} for us. No garrison of ours is left empty for it.
@ruthless
{P} has {Guard}, and we need not wait for a better day. Our chance is {C}.
@beloved
{P} has {Guard}, and a quick end is the kindest one. Our chance is {C}.
@patient
I do not like haste, but {P} has {Guard} today and may have more tomorrow. Our chance is {C}.
@world
With {P} we would hold every province of {W}, and our chance is {C}. A whole world is worth more than its parts.
@rival
{A} is close to a claim with {M} provinces, and this takes one from them. Our chance is {C}.
@rebels
The Rising holds {P} with {Guard}, and every province near {it} hears of that. We take {it} back with a chance of {C}.
@throne
Whoever wants the seat needs {P} first. It has {Guard}, and our chance is {C}.
@raa
{P} has {Guard}. Our chance is {C}.
@any
{P} is worth the march: {Guard} there, and a chance of {C} for us. What guards our own land does not move.
We can take {P} this turn. They have {Guard}, our chance is {C}, and our own walls stay full.
@proud
{P} will look better in our colors. {Guard} there, and a chance of {C} for us.
@devoted
{P} could be yours by morning, my liege: {Guard} there, and a chance of {C}. I have left enough at home.
@ruthless
They left {Guard} in {P}. Our chance is {C}, and it will be smaller once they notice.
@beloved
{P} has {Guard}, and nobody there sings songs about them. Our chance is {C}.
@patient
I have waited for this one. {P} has {Guard}, and our chance is {C}.
@sly
{P} has {Guard}, and I have checked twice who could send more. Our chance is {C} as long as nobody talks about it.
@patient
Our chance in {P} is {C} today, against {Guard}. I have looked for a reason to wait, and I have not found one.
@due
The legions that we raised for {P} are ready. They have {Guard}, and our chance is {C}.
This is the turn for {P}, as we planned it. {Guard} there, and a chance of {C} for us.
We said that we would take {P} when we have the legions, and now we have them. Our chance is {C}, against {Guard}.
@due raa
{P} now, as planned. {C}.
@due patient
We waited a turn for {P}, and it was worth it. Our chance is {C} now, against {Guard}.

[why break]
@any
{A} wins in {Left}. With these legions we break the claim with a chance of {C}.
Nothing else matters while that claim stands, and it ends in {Left}. This breaks it with a chance of {C}.
@rain
An Iron Rain on {T} ends that claim today, with a chance of {C}. It burns much helium-3, and there will be no better day for it.
{A} wins in {Left}, and they guard {T} against the ground. From the sky we take it with a chance of {C}.
@alone
This is probably not enough alone, because {Many} must fall in {Left}. It is still better than to watch them win.
Alone we can hardly stop {A} now. But whoever else marches against them needs less luck when we march as well.
{D} is at war with {A} as well, so we do not have to do all of it. {Many} must fall in {Left}, and this begins with {N}.
@begin
{A} wins in {Left} unless we take {T}, or {Many}. This takes {N} of them now, with a chance of {C}, and the rest must follow.
We cannot break that claim in one turn, but we can begin today. {Many} must fall in {Left}, and this takes {N}, with a chance of {C}.

[why force]
@gamble
Our chance is {C} against {Guard}, unless help comes in time. They are a minor House, so force costs {Shame} standing and {Gold} Gold loyalty.
{Guard} in {P}, and {C} for us if nobody runs to help them. Force against a minor House costs {Shame} standing and {Gold} Gold loyalty.
@help
Our chance is {C} against {Guard}, or {L} if their neighbors help. Force against a minor House costs {Shame} standing and {Gold} Gold loyalty.
{P} falls with a chance of {C}, or {L} if help comes in time. They did us no harm, so it costs {Shame} standing and {Gold} Gold loyalty.
@any
{P} has {Guard}, and our chance is {C}. Force against a minor House costs {Shame} standing and {Gold} Gold loyalty.
We take {P} with a chance of {C}, against {Guard}. Nobody gave us a reason, so it costs {Shame} standing and {Gold} Gold loyalty.
{Guard} guard {P}, and no great House stands behind them. Our chance is {C}, and the price is {Shame} standing and {Gold} Gold loyalty.
@world
With {P} we would hold every province of {W}, and our chance is {C}. Force costs {Shame} standing and {Gold} Gold loyalty, and that is worth it.
@throne
Whoever wants the seat needs {P}, and our chance is {C}. Force costs {Shame} standing and {Gold} Gold loyalty, and I would pay that.
@proud
{P} would rather be asked than taken, and our chance is {C}. Force costs {Shame} standing and {Gold} Gold loyalty, if we have no time to ask.
@devoted
We could take {P} for you with a chance of {C}, my liege. People will talk, and it costs {Shame} standing and {Gold} Gold loyalty.
@ruthless
{P} has {Guard}, and our chance is {C}. It costs {Shame} standing and {Gold} Gold loyalty, and by next year nobody will remember.
@beloved
Our chance in {P} is {C}, against {Guard}. It will not make us loved: {Shame} standing and {Gold} Gold loyalty.
@patient
Envoys would be cheaper, but {P} can be ours this turn with a chance of {C}. Force costs {Shame} standing and {Gold} Gold loyalty.
@raa
{P}: {C}. It costs {Shame} standing and {Gold} Gold loyalty.

[why build]
@any
{N} credits lie still and earn nothing. A {Works} {at} brings {Gift} on every turn that is left, and there are {Left}.
We have {N} credits that nobody uses. This {Works} brings {Gift} a turn, and it stands for {Left}.
A {Works} {at} brings {Gift} each turn. With {N} credits in the vault we can afford to think of later.
@patient
Build while nobody is looking, my liege. A {Works} {at} brings {Gift} a turn, and we have {N} credits lying still.
@ruthless
Credits do not fight, but they pay those who do. A {Works} {at} brings {Gift} a turn.
@raa
{Gift} more each turn. We have the {N} credits.

[why last]
@any
Nothing has to stay at home on the last turn, and the Senate counts {N} points for a province. The best chance is {P}, with {C}.
@any
Every province counts {N} points tonight, and no garrison has to hold until tomorrow. Our best chance is {P}, with {C}.

[why war]
@any
{A} gave us a just cause, so this war costs no standing. {P} falls with a chance of {C}, and the Senate counts {N} points for a province.
There is no time left for them to strike back. We have a just cause against {A}, and {P} falls with a chance of {C}.
The Senate leans to somebody else, and only land can change that. Against {A} we have a just cause, and a chance of {C} in {P}.
@proud
{A} has insulted us, and we have been polite about it until now. {P} falls with a chance of {C}, and it costs us nothing.
@ruthless
We kept this just cause against {A} for a good day, and this is the day. {P} falls with a chance of {C}.
@patient
I have waited with this, my liege, and now there is nothing left to wait for. We have a just cause, and a chance of {C} in {P}.
@raa
A just cause against {A}, and {P} at {C}. Now or never.

[why claim]
@spare ground
Everything for it is there, and we must hold on for {Left}. Next turn our weakest point is {P}, with a chance of {C} to fall, but we can lose {Few}.
@spare sky
Everything for it is there, and we can lose {Few} in these {Left}. Next turn an Iron Rain could take {P}, with a chance of {C}.
@spare ground fill
We can lose {Few} and still hold the claim for {Left}. Fill {P} first, because next turn it could fall with a chance of {C}.
@tight ground
Everything for it is there, and we must hold on for {Left} without losing any land. Next turn the weakest point is {P}, with a chance of {C} to fall.
@tight sky
Everything for it is there, but we must not lose any land for {Left}. Next turn an Iron Rain could take {P}, with a chance of {C}.
@safe
Everything for it is there, and nothing of ours is in danger on the next turn. We must hold on for {Left}.

[why visit]
@last
{P} joins us with this visit, garrison and all, unless somebody else comes first.
One more visit is all they need, and then {P} is ours without a fight.
@more
They trust us at {N} of {Goal}, and {Visits} would bring us {P} without a fight.
@last
{D} is ready to kneel. One more visit, and {P} should join us with everybody who stands guard there.
@last proud
{D} wants to be asked once more. Let us ask, and {P} is ours.
@last beloved
{D} likes us already. One more evening at their table, and {P} joins us without a battle.
@last raa
One more visit, and {P} is ours.
@more
We stand at {N} of {Goal} with {D}. After {Visits} {P} is ours, and nobody has to die for it.
@more patient
{D} trusts us at {N} of {Goal}. Friendship is slow, but {Visits} from now {P} is ours, garrison and all.

[why duel]
@any
{Foe} {How}, so {who} should choose {Way}. That wins with a chance of {C}, and nobody dies.
Our blade against theirs: {who} wins with a chance of {C} by choosing {Way}. {Foe} {How}, and everybody knows it.
@any
Nobody dies in a duel to a yield, and the winner is talked about for weeks. {who} wins with a chance of {C} by choosing {Way}.
@bellona
This is what we are good at, my liege. {Foe} {How}, so {who} chooses {Way} and wins with a chance of {C}.
@raa
{Foe} {How}. {Way} beats that: {C}.

[why law]
@any
It brings {Gift}, and there are {N} turns left to enjoy it. A reform is worth most on the day it is made.
@any
The earlier a law is made, the longer it works for us. This one brings {Gift}, for {N} more turns.
There are {N} turns ahead of us, and this brings {Gift}. Little else that influence buys pays for so long.
@raa
{Gift}, for {N} more turns.

[why reward]
@any
{who} has {L} loyalty, and one bribe could bring that below {Break}. This lifts it to {N}.
At {L} loyalty {who} is worth a bribe to our enemies. A reward now makes that {N}.
@proud
{who} has {L} loyalty, and others can count as well as I can. This lifts it to {N}.
@devoted
{who} serves you with {L} loyalty, and it should not be like that. This lifts it to {N}.
@ruthless
A reward costs less than a traitor. {who} stands at {L}, and this makes it {N}.
@beloved
{who} stands at {L}, and a kind word does more with a gift behind it. This lifts it to {N}.
@patient
{who} stands at {L}, and that is a slow kind of danger. This lifts it to {N}.

[why favor]
@edge
They stand at {L}, close to {Fall}. This lifts them to {N}.
One bad turn more, and your {Colors} do less for you. They stand at {L}, and this brings them to {N}.
@edge proud
I do not like to ask anybody for loyalty, but at {L} we had better ask. This brings them to {N}.
@edge devoted
They stand at {L}, my liege, and they want to be seen by you. This lifts them to {N}.
@edge ruthless
At {L} they are close to {Fall}, and that would cost more than this favor. It brings them to {N}.
@edge beloved
They stand at {L}, and speak of you less kindly than they used to. This lifts them to {N}.
@edge patient
It is cheaper to keep them than to win them back. They stand at {L}, and this brings them to {N}.
@edge raa
They stand at {L}. With this it is {N}.
@low
They stand at {L}, and work suffers for it in every province. This lifts them to {N}.
@edge
At {L} they still work, but one bad turn could change that. This brings them to {N}.
@low
At {L} they give us less than they could. This brings them to {N}.

[why calm]
@soft
The Rising {at} stands at {N}%, and this takes {R} off it. The Reds remember who sent help.
At {N}% it takes little to set them off, and this takes {R} off that. Bread is cheaper than a garrison.
@hard
The Rising {at} stands at {N}%, and this takes {R} off it. Your Reds will resent it.
@strike
Nobody works {at} until the strike ends, and relief ends it at once.
@soft
It stands at {N}% {at}, and this takes {R} off that. Whoever is fed listens less to the Rising.

[why sell]
@any
We are {N} credits short this turn, and unpaid legions walk away. We would still have {M} helium-3.
@any
The pay of our legions is {N} credits short. Luna buys helium-3 on every turn, and we would still have {M}.

[why trade]
@any
We have {H} helium-3 and only {N} credits. Luna pays {Gift} for it, and {M} helium-3 are enough for our fleets.
Our tanks hold {H} helium-3, and there are {N} credits for everything else. This brings {Gift}, and legions are paid in credits.
Nobody wins with a full tank and an empty purse. We keep {M} helium-3, and have {Gift} credits more to spend.
I would rather have {Gift} credits at work than {H} helium-3 asleep. We still keep {M}.

[why truce]
@two
We are at war with {Wars} on our border, and {A} would probably agree. They hold {N} provinces, so theirs is the land that we need least.
@one
{A} has {Host} at our border, more than we have there, and would probably sign. Until {Until} those legions would stay where they are.
@two
{A} would probably sign, and holds {N} provinces. We have {Wars} against us at the border, and after this it is one less.
""";

    // ------------------------------------------------------------ a word before an order

    const string Beforehand = """
[before war]
@any
# War with {A}
@claim
Their claim gives us a just cause, so this war costs nothing but the war itself. {A} wins in {Left} if nobody comes.
@far
# {A} is out of reach
We share no border with {A}, so this war wins us nothing yet. It only ends the peace, and both sides will feel it.
@open
# {A} could strike back
Once we are at war, {A} can come for {F} from next turn on, with a chance of {B}. Fill that garrison before you send the letter.
@wars
# Another war
We are already at war with {Wars}, and this adds {A} to the list. Legions can only stand in one place at a time.
@first
If we march on the same turn, {P} falls with a chance of {C}. After that they will know, so do not declare it without marching.
@just
We have a just cause against {A}, so it costs us nothing to say so. They can also declare it on us, and choose the day.
@greed
We have no just cause, so this costs {Price} influence and {Shame} standing. It pays only if we take land before they are ready.

[before breaking]
@any
# This breaks our word
We swore a truce with {A} until {Until}. Breaking it costs {Shame} standing, and they will hardly sign with us again.
@devoted
We swore a truce with {A} until {Until}, my liege. Breaking it costs {Shame} standing, and I would have to look them in the eye.
@ruthless
Breaking the truce with {A} costs {Shame} standing. If we do it, then on a turn when it wins us more than one province.
@raa
{A} has our word until {Until}. Do not break it.

[before truce]
@any
# A truce with {A}
@human
I cannot tell you what they will say, because a person leads {A}. Asking costs {Price} influence either way.
@closed
# {A} should say no
I expect a no from {A} today. The {Price} influence would be gone, and we would have nothing to show for it.
@doubtful
{A} will probably refuse. It costs {Price} influence to ask, so wait until they need the peace more than we do.
@open
{A} could say yes or no to this. It costs {Price} influence to ask, and a yes would free every legion on that border until {Until}.
@eager
{A} needs this more than we do, and should agree. It would hold until {Until}, and those legions could go elsewhere until then.

[before bribe]
@any
# A bribe for {who}
@devoted
# {who} is loyal
{who} is devoted to {A}, and money hardly moves them. We would be found out with a chance of {C}, so choose somebody else.
@risky
# They would find out
We would be found out with a chance of {C}, and that gives {A} a just cause and costs us {Shame} standing.
@office
{who} wants another office, so their loyalty falls even without us. We are found out with a chance of {C}.
@plain
This could cost {who} up to {N} loyalty, and we are found out with a chance of {C}. It takes several before anybody leaves a House.

[before reform]
@any
# {Law}
@hurt
# Your {Colors} will slow down
Your {Colors} stand at {L} and lose {N} by this, and then they no longer work with all their strength. Do them a favor first.
@late
With {Left} to go it will not pay for itself any more. It still counts {Each} points in the Senate.
@cure
Your {Colors} stand at {L}, and this brings them {N}. That is the cheapest way back to a House that works.
@early
We have {Left} left to use it, so it is worth more today than on any later day. Your {Colors} gain {N} loyalty.

[before guest]
@any
# {Who} as a guest
@me
# You would send me
You would send me, my liege, and then you hear nothing from me until {Until}. {A} would listen to every word that I say.
@doubtful
# {A} may refuse
{A} is not looking for peace with us. They may send {who} back at the gate, and all of us would hear about it.
@imperator
{who} leads our legions, and would sit at their table until {Until}. Our legions fight without a commander for as long.
@heir
{who} would live with {A} until {Until}, and we would have nobody to send into a duel for as long.

[before duel]
@any
# {who} against {Foe}
@low
# {Foe} is better
{who} wins only with a chance of {C}. I would not send them, and nobody has asked us to.
{Foe} is the better blade, and {who} wins only with a chance of {C}. It costs us less to keep the glove in the drawer.
@way
{Foe} {How}, so let {who} choose {Way}. As ordered, our chance is {C}.
@death
We win with a chance of {C}, and then the choice is yours. If {who} loses, it is theirs, so think of who would replace {who}.
@good
{Foe} {How}, and you have seen it as well as I have. We win with a chance of {C}.
{who} is ready, and {Foe} {How}. We win with a chance of {C}.
{Foe} {How}. If {who} keeps to the plan, our chance is {C}.

[before march]
@any
# {P} is left open
That leaves {Guard} in {P}, and that province could then fall with a chance of {C}. Send fewer, or fill {it} on the same turn.
@raa
{P} keeps {Guard}, and falls with a chance of {C}. Send fewer.
""";
}
