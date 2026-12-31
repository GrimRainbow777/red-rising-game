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
    static string Legions(int n) => n == 0 ? "no legion" : Count(n, "legion");
    static string First(string name) => name.Split(' ')[0];
    static string NameOf(HouseId h) => "House " + Lore.Of(h).Name;

    sealed partial class Desk
    {
        /// <summary>What can stand in the gaps of a text. An empty word counts as a gap that nobody can fill.</summary>
        Dictionary<string, string> Words(params (string Slot, string Word)[] more)
        {
            var d = new Dictionary<string, string> { ["Sir"] = Voice == Voice.Steward ? "dominus" : "my liege", ["Seat"] = v.Prize, ["T"] = Lore.InText(v.Throne), ["Need"] = $"{v.ClaimRegions}", ["Fame"] = $"{Balance.ClaimStanding:0}", ["Break"] = $"{Balance.Breaking:0}", ["Goal"] = $"{Balance.CourtGoal:0}", ["End"] = $"{v.Turns}" };
            foreach (var (slot, word) in more) d[slot] = word; return d;
        }
        /// <summary>The sentence for a matter in the voice of whoever speaks. The same moment always gives the same words.</summary>
        /// <param name="now">Words that are true about the matter, apart from those about the speaker.</param>
        /// <param name="must">One of these words has to stand above the line, because nothing else would be true.</param>
        /// <param name="nth">0 for the line that fits best, 1 for the next one, so that two places do not say the same.</param>
        string Say(string section, Dictionary<string, string> words, string now = "", string must = "", int nth = 0, int salt = 0) => (Voice == Voice.Full ? Pick(section, words, now, must, nth, salt) : null) ?? Pick("plain " + section, words, now, "", 0, salt) ?? "";
        string? Pick(string section, Dictionary<string, string> words, string now, string must, int nth, int salt)
        {
            if (!script.TryGetValue(section, out var all)) return null; if (words.GetValueOrDefault("Turn", "") is not "" and var turn) words["Until"] = int.Parse(turn) > v.Turns ? "the match ends" : "turn " + turn; var tags = now.Split(' ').Concat(speaker).ToHashSet(); var needs = must == "" ? null : must.Split(' ');
            var fit = all.Where(l => !l.Title && Fits(l, tags, words) && (needs == null || l.When.Any(needs.Contains))).Select(l => (Line: l, At: At(l, salt))).OrderBy(x => x.At).ToList();
            if (fit.Count == 0) return null; var line = fit[Math.Min(nth, fit.Count - 1)].Line; chosen = line.Mark; return Broadcast.Fill(line.Text, words).Replace(" 1 provinces", " 1 province");
        }
        string Title(string section, Dictionary<string, string> words, string now = "")
        {
            var tags = now.Split(' ').ToHashSet(); return script.GetValueOrDefault(section)?.Where(l => l.Title && Fits(l, tags, words)).OrderByDescending(l => l.When[0] == "any" ? 0 : l.When.Length).Select(l => Broadcast.Fill(l.Text, words)).FirstOrDefault(t => t.Length <= LongestTitle) ?? "";
        }
        static bool Fits(Line l, HashSet<string> tags, Dictionary<string, string> words) => l.When.All(t => t == "any" || tags.Contains(t)) && l.Slots.All(s => words.GetValueOrDefault(s, "") != "");
        /// <summary>The smaller, the sooner the line is picked. The more it knows about the moment, the better its chances.</summary>
        double At(Line l, int salt)
        {
            double weight = l.When[0] == "any" ? 1 : l.When.Length > 1 ? 5 : 2.5; if (used.Contains(l.Mark) || memory.Heard.TryGetValue(l.Mark, out int turn) && v.Turn - turn < Fresh) weight *= .001;
            double u = (new Rng(((ulong)(uint)(v.Salt * 31 + v.Seat) << 32) ^ (ulong)(uint)(l.Mark + v.Turn * 7919 + salt * 104729)).Next() >> 12) / (double)(1UL << 52); return -Math.Log(Math.Max(u, 1e-12)) / weight;
        }
        /// <summary>The line that was chosen last, for the memory, and those that stand in this council already.</summary>
        int chosen; readonly HashSet<int> used = [];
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

[claim made]
@any
# {A} claims the seat
{A} has claimed {Seat}, and wins in {Left}. To stop them, we take {T}, or {Many}.
In {Left} this match belongs to {A}. Nothing else we do this turn matters as much as {T}.
@reach
{A} wins in {Left}. Their weakest province within our reach is {P}, and we would take it with a chance of {C}.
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

[fleet]
@any
# A fleet over {W}
@war
# An Iron Rain could take {P}
The fleet of {A} lies over {W}, where we hold {Lands}. An Iron Rain could take {P}: {C}.
An Iron Rain of {A} could take {P} this turn, with a chance of {C}. Their fleet is already over {W}.
@coming
# A fleet is close to {W}
The fleet of {A} is one lane away from {W}, where we hold {Lands}. If it sails now, an Iron Rain can fall from next turn on.
@peace
The fleet of {A} lies over {W}, where we hold {Lands}. We are at peace, but fleets do not travel for the view.
@war proud
{A} has put a fleet over {Lands} of ours, and {P} could fall: {C}. I call that bad manners, and I want it answered.
@war devoted
{P} could fall to an Iron Rain of {A}, with a chance of {C}. Please send legions there before anything else, my liege.
@war ruthless
The fleet of {A} is over {W}, and {P} could fall: {C}. Our own fleet could meet theirs there, and settle it.
@beloved
The fleet of {A} is over {W}, and the people in {Lands} of ours can see its lights. Legions in the streets would calm them.
@war patient
The fleet of {A} is over {W}, and {P} could fall: {C}. An Iron Rain burns much helium-3, so a strong garrison may put them off.
@war sly unseen
{A} could drop about {Host} on {P}, with a chance of {C}. That number is my estimate, because nobody has counted their garrisons.
@raa
The fleet of {A} is over {W}, and we hold {Lands} there.

[massed]
@any
# {P} could fall
@peace
# {A} could come for {P}
@any
@several
{Wars} can reach {P} this turn, and we have {Guard} there. If all of them come, it falls with a chance of {C}.
{P} has {Wars} at its borders and {Guard} inside. If they come together, it falls with a chance of {C}.
@several raa
{Wars} around {P}. {Guard} there, and a chance of {C} that it falls.
@many
{N} of our provinces could fall this turn. The worst is {P}, where {A} has {Host} next door and a chance of {C}.
{A} has {Host} beside {P}, and could take it with a chance of {C}. It is the worst of {N} places where our border is thin.
{A} has {Host} beside {P}, and we have {Guard} there. If they all come, it falls with a chance of {C}.
{Host} of {A} stand next to {P}. If they march, we lose it with a chance of {C}.
@peace
{A} has {Host} beside {P}, and we are at peace. They could declare war and march on the same turn: {C}.
@peace proud
{A} has {Host} beside {P}, and we have {Guard}. We are at peace, but I do not like it when neighbors count our windows.
@peace devoted
{A} has {Host} beside {P}, my liege, and only peace keeps them out. If it ends, the chance is {C}.
@peace ruthless
{A} has {Host} beside {P}, and only peace between them and a chance of {C}. Peace is a word, and legions are legions.
@peace patient
{A} has {Host} beside {P}, and we are at peace. A fort built now would be old and strong by the day that changes.
@peace raa
{Host} of {A} beside {P}. Peace, for now.
@proud
{Host} of {A} stand beside {P}, and we have {Guard} there. They hope that nobody looked, so let them see that somebody did.
@devoted
{A} has {Host} beside {P}, and could take it with a chance of {C}. I ask for one thing, my liege: more legions there.
@ruthless
{A} has {Host} beside {P}, and a chance of {C} to take it. Strike them first, or make it cost them too much.
@beloved
The people {at} have counted {Host} of {A} next door, and we have {Guard} there. Give them walls, or give them company.
@patient
{A} has {Host} beside {P}, and a chance of {C} to take it. A fort costs less than a province, and it stays.
@sly
{A} keeps {Host} next to {P}. Nobody feeds that many legions in one place without a reason.
@raa
{Host} of {A} beside {P}. We have {Guard} there.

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
Both of our enemies, {A} and {D}, have a truce until {Until}. Each of them can now send more against us.
@peace
{A} and {D} have sworn not to fight each other before turn {Turn}. That gives them time to look around, and we are easy to see.
@proud
{A} and {D} have a truce until {Until}. When two Houses agree, it is often about a third, and I would hate to be flattered.
@devoted
{A} and {D} have a truce until {Until}. Let me go through our garrisons with you tonight, my liege.
@ruthless
{A} and {D} have a truce until {Until}. If we must fight one of them, choose the weaker, and choose soon.
@war beloved
{A} and {D} have a truce until {Until}. We could make one of our own, and asking costs {Price} influence.
@patient
{A} and {D} are bound until {Until}. Let us use that time as well as they will.
@sly
{A} and {D} have a truce until {Until}. Some truces are broken, but plan as if this one holds.
@raa
Truce between {A} and {D} until {Until}. Expect more of them here.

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
{A} has declared war on us, and {P} is in the most danger: {C}. Legions there first, and everything else later.
{A} is at war with us as of now, and could take {P} this turn with a chance of {C}. No other place needs your legions more.
@far
{A} has declared war on us, but none of their legions can reach our {Lands} this turn. Use the time to close the way.
@safe
{A} has declared war on us, but they have only {Host} on our border. {P} would fall with a chance of {C}, so we have time to get ready.
@safe raa
War with {A}. {Host} on our border, and {P} would hold for now.
@near broken
{A} has broken its truce with us, and could take {P}: {C}. Everybody heard them swear, so they pay for it in standing.
@near claim
{A} has declared war to stop our claim, and {P} is the way in: {C}. We have to hold for {Left}.
@near cause
{A} has declared war on us with a just cause, and {P} is in the most danger: {C}. Nobody will blame them, so do not wait for help.
@near greed
{A} has declared war on us without a just cause, and could take {P}: {C}. It cost them standing, and it should cost them more.
@near proud
{A} has declared war on us, and could take {P} with a chance of {C}. I was beginning to feel overlooked.
@near devoted
{A} has declared war on you, my liege, and {P} is in the most danger: {C}. Tell me what you need, and you will have it.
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
{A} has declared war on us, and could take {P}: {C}. People attack what they are afraid of, and I take it as a compliment.
@near raa
War with {A}. {P} is in the most danger: {C}.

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
{P} is at {N}%, just below open revolt. Calm it this turn, because from {Hot}% on it can break out at any time.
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
# {P} is weak
@minor
{P} has {Guard}, and no great House behind it. With {Host} from next door we take it with a chance of {C}.
@war
{A} has {Guard} in {P}, and we are at war already. {Host} would take it with a chance of {C}.
@peace
{A} has {Guard} in {P}, and we could take it with a chance of {C}. It needs a declaration of war first, and that costs {Price} influence and {Shame} standing.
@cause
{A} has {Guard} in {P}, and we could take it with a chance of {C}. We have a just cause, so declaring war costs nothing.
@proud
{P} could be ours this turn, with a chance of {C}. It would look better in our colors.
@devoted
{P} could be yours this turn, my liege, with a chance of {C}. I have checked twice that no garrison is left empty for it.
@ruthless
{P} has {Guard}, and we take it with a chance of {C}. Weakness like that is an invitation.
@beloved
{P} has {Guard}, and we take it with a chance of {C}. Be quick and be kind, and they will hardly notice the change.
@patient
{P} has {Guard}, and we take it with a chance of {C}. I rarely say this, but do not wait until they fill it.
@sly reach
{P} has {Guard}, and falls with a chance of {C}. It also opens the way to {F}.
@raa
{P} has {Guard}. We take it with a chance of {C}.

[claim now]
@any
# You can claim the seat
We hold {T}, {N} provinces and {S} standing, so you can claim {Seat} this turn. We would have to hold on for {Left}.
The claim is ready: {N} provinces, {S} standing and willing Golds. The weakest point is {P}, which could fall with a chance of {C}.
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
@sly
You can claim now, and hold for {Left}. Our truces end with the claim, so fill {P} first: it could fall with a chance of {C}.
@raa
You can claim now. Hold {T} and {Need} provinces for {Left}.

[claim early]
@any
# A claim would be too early
@late
# It is too late for a claim
A claim made now needs until turn {Turn}, and the match ends on turn {End}. Land and standing are worth more to us than a claim.
@throne
You could claim now, but {T} would fall next turn with a chance of {C}. Put more legions there first, and then claim.
If you claim now, {T} falls next turn with a chance of {C}. We have {Guard} there, and that is not enough, my liege.
@spare
You could claim now, but we hold {N} provinces and need {Need}. If {P} falls, the claim falls with it, and that chance is {C}.
@proud
You could claim now, but {P} could fall with a chance of {C}. A claim that fails costs up to {Shame} standing, and I will not watch them laugh.
@devoted
You could claim now, but {P} could fall with a chance of {C}. I want to see you in that seat for longer than one turn, my liege.
@ruthless
You could claim now, but {P} could fall with a chance of {C}. Break whoever stands next to it first, and then claim.
@beloved
You could claim now, but {P} could fall with a chance of {C}. Our truces protect us today, and a claim ends all of them.
@alone patient
You could claim now, but {P} could fall with a chance of {C}. The seat will still be there when our garrisons are full.
@sly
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
{A} holds {P} now, with {Guard} there. With what stands next door we could take it back with a chance of {C}.
{P} is lost, but {A} has only {Guard} in it. We could have it back this turn with a chance of {C}.
@gone
{A} holds {P} now, with {Guard} there, and that is too much for what we have next door. Look at the land behind it, because that is the border now.
{P} is lost, and {A} keeps {Guard} there. We need more legions beside it before we can ask for it back.
@rebels
{P} belongs to the Rising now, with {Guard} behind its gates. In every province next to it the Rising grows faster from today.
@unheeded
We lost {P}. I had it at {F}, and next time I will say it louder.
@unheeded devoted
We lost {P}. I had it at {F}, my liege, and I should have insisted.
@unheeded patient
We lost {P}. I had it at {F}, but there is no use in counting that now, so let us look at what is next.
@unheeded raa
{P} is lost, and I had it at {F}. Now we hold the rest.
@back proud
{A} sits in {P} with {Guard}, and thinks that it is over. We could take it back with a chance of {C}.
@back ruthless
{A} has {Guard} in {P}, and they are tired today. We take it back with a chance of {C}, and it will not get better.
@back raa
{P} is lost. We take it back with a chance of {C}.

[seat weak]
@any
# {T} could fall
{T} could fall this turn with a chance of {C}. We have {Guard} there, and no place on the map matters more.
{A} could take {T} this turn with a chance of {C}. Whoever holds it can claim {Seat}, so let it be us.
@claiming
# Our claim could fall
{T} could fall this turn with a chance of {C}, and our claim falls with it. Every legion that can reach it should go there.
If {A} takes {T}, our claim is over, and the chance of that is {C}. Nothing else is worth a legion this turn.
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
The Rising holds {P} now, with {Guard}, right beside our land. In every province next to it the Rising grows faster from today.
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
The Praetorians respect {A} more than us, with {S} standing against our {N}. In the last turns of the match that could cost us {T}.
@heir
# The Praetorians look to us
The Praetorians have had enough of {A}, and look to us. This turn they could open {T}, with a chance of {C}.

[senate]
@behind
# The Senate leans to {A}
If the match ended today, the Senate would choose {A}: {M} points before it counts their Colors, and {N} for us with ours. We have {Left}.
{A} has {M} points before the Senate counts their Colors, and we have {N} with ours. A province is worth {Each}, and we have {Left}.
@close
# The Senate is undecided
{A} has {M} points before the Senate counts their Colors, and we have {N} with ours. One province could decide it, and we have {Left}.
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
There is a blood feud between us and {A} now, who hold {N} provinces. From today both of us can declare war without shame.
@ruthless
There is a blood feud between us and {A}, who hold {N} provinces. A war costs neither of us standing now, so be the one who picks the day.
@patient
There is a blood feud between us and {A}, who hold {N} provinces. In peace a feud cools by itself, if we let it.
@raa
Blood feud with {A}. {N} provinces against us.

[reform]
@any
# {A} makes a new law
{A} has proclaimed a reform: {Law}. That is number {N} for them, and the Senate counts each one.
@merit
{A} has proclaimed a reform: {Law}. Their troops fight 10% better from today, and {Host} of them are next door.
@quality
{A} has proclaimed a reform: {Law}. Whoever tries to bribe their people is found out more often now.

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

[our truce]
@any
# Our truce with {A} holds
Our truce with {A} holds until {Until}. Until then the legions on that border can go where we need them.
@forever
Our truce with {A} holds until the match ends. The legions on that border can go where we need them.
@raa
Truce with {A} until {Until}. Use those legions elsewhere.

[neighbor]
@war
# {A} is at our border now
{A} holds {P} now, right beside {F}, and we are at war. From there they could take {F} with a chance of {C}.
@peace
# {A} is next door now
{A} holds {P} now, right beside {F}. We are at peace with them, and they have {Host} there.

[lost to words]
@any
# {D} chose {A}
{D} has opened its gates to {A}. Our trust there had reached {N} of {Goal}, and it is worth nothing now.

[world taken]
@any
# {A} holds all of {W}
{A} holds every province of {W} now. {Gift} One province taken from them there ends it.

[fallen]
@any
# {A} is no more
{A} has lost its last province. {N} great Houses are left, and we are one of them.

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
[plain fleet]
@any
The fleet of {A} lies over {W}, {Sir}. We hold {Lands} there.
[plain massed]
@any
{A} has {Host} beside {P}, {Sir}. We have {Guard} there.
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
@far
{A} has declared war on us, {Sir}. Their legions cannot reach our {Lands} this turn.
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
{P} has {Guard}, {Sir}. We could take it with a chance of {C}.
[plain claim now]
@any
Everything for a claim is there, {Sir}: {T}, {N} provinces and {S} standing.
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
[plain seat weak]
@any
{T} could fall with a chance of {C}, {Sir}. We have {Guard} there.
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
[plain our truce]
@any
Our truce with {A} holds until {Until}, {Sir}.
@forever
Our truce with {A} holds until the match ends, {Sir}.
[plain neighbor]
@any
{A} holds {P} now, {Sir}. That is next to {F}.
[plain lost to words]
@any
{D} has joined {A}, {Sir}. We had {N} of {Goal} trust there.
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
@land
{A} could take {P} with a chance of {C}.
@sky
An Iron Rain of {A} could take {P} with a chance of {C}.
@truce
No enemy can reach us this turn. The truce with {A} ends in {Left}.
@peace
No enemy can reach us this turn. {A} is at peace with us, and could take {P} with a chance of {C}.
@none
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
@fuel
The House has {N} helium-3.
@rich
The House has {N} credits that nobody uses.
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
{A} will refuse, {Sir}. The {Price} influence would be gone.
@doubtful
{A} will probably refuse, {Sir}. It costs {Price} influence to ask.
@open
{A} would probably agree, {Sir}, until {Until}.
@eager
{A} will agree, {Sir}, until {Until}.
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

[council place]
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

[council danger]
@claim
{A} wins in {Left}. Everything else on this page comes after that.
@land
The weakest place we have is {P}: {A} could take it with a chance of {C}.
@sky
An Iron Rain of {A} could take {P} with a chance of {C}. We have {Guard} there.
@truce
Nobody we are at war with can reach us this turn. Our truce with {A} ends in {Left}, and that is the next date to watch.
@peace
No enemy can reach us this turn, but {A} stands beside {P} with only a peace between us. If they declare war, it falls with a chance of {C}.
@none
Nobody we are at war with can reach us this turn. That is worth more than a victory, so let us use it.

[council wait]
@any
Keep what we have this turn. Nothing that I can see is worth its price, and our influence will be worth more on the next one.
Use this turn for what you want, because nothing is pressing. That does not happen often.
@ruthless
I have nothing for you this turn. Build, and let the others make a mistake.
@patient
Nothing, my liege. A quiet turn is not a lost one.
@raa
Nothing this turn. Wait.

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
[rival human]
@any
{A} has {N} provinces and {S} standing. A person leads them, so watch what they do and trust nothing that I guess.
[rival claim]
@any
{A} has claimed {Seat} and wins in {Left}. They will now guard {T} above everything else.
[rival soon]
@any
{A} has {N} provinces and lacks {Lack} for a claim. Whatever they do next will be about that.

[heeded]
@any
You took my advice last turn, and {P} is ours. I will try not to mention it too often.
@beloved
You took my advice last turn, and {P} is ours. Let us say in public that it was your idea.
@raa
{P} is ours. Good.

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

[why strike]
@any
{P} has {Guard}, and we take it with a chance of {C}. No garrison of ours is left empty for it.
Our chance is {C}, against {Guard}. Everything that must stay at home stays at home.
@proud
{P} has {Guard}, and it offends me to see it so badly kept. We take it with a chance of {C}.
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
The Rising holds {P} with {Guard}, and every province near it hears of that. We take it back with a chance of {C}.
@throne
Whoever wants the seat needs {P} first. It has {Guard}, and our chance is {C}.
@raa
{P} has {Guard}. Our chance is {C}.

[why break]
@any
{A} wins in {Left}. With these legions we break the claim with a chance of {C}.
Nothing else matters while that claim stands, and it ends in {Left}. This breaks it with a chance of {C}.

[why last]
@any
Nothing has to stay at home on the last turn, and the Senate counts {N} points for a province. The best chance is {P}, with {C}.

[why claim]
@any
Everything for it is there. The weakest point is {P}, which could fall next turn with a chance of {C}, and we must hold on for {Left}.

[why visit]
@last
{P} joins us with this visit, garrison and all, and without a battle.
One more visit is all they need, and then {P} is ours without a fight.
@more
They trust us at {N} of {Goal}, and {Visits} would bring us {P} without a fight.

[why duel]
@any
{Foe} {How}, so {who} should choose {Way}. That wins with a chance of {C}, and nobody dies.
Our blade against theirs: {who} wins with a chance of {C} by choosing {Way}. {Foe} {How}, and everybody knows it.

[why law]
@any
It brings {Gift}, and there are {N} turns left to enjoy it. A reform is worth most on the day it is made.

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

[why calm]
@soft
The Rising {at} stands at {N}%, and this takes {R} off it. The Reds remember who sent help.
At {N}% it takes little to set them off, and this takes {R} off that. Bread is cheaper than a garrison.
@hard
The Rising {at} stands at {N}%, and this takes {R} off it. Your Reds will resent it.
@strike
Nobody works {at} until the strike ends, and relief ends it at once.

[why sell]
@any
We are {N} credits short this turn, and unpaid legions walk away. We would still have {M} helium-3.

[why truce]
@any
We are at war with {Wars} on our border, and {A} would probably agree. They hold {N} provinces, so theirs is the land that we need least.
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
# {A} will say no
{A} will not agree to this today. The {Price} influence would be gone, and we would have nothing to show for it.
@doubtful
{A} will probably refuse. It costs {Price} influence to ask, so wait until they need the peace more than we do.
@open
{A} would probably agree, and it would hold until {Until}. It costs {Price} influence, and frees every legion on that border.
@eager
{A} needs this more than we do and will agree. It holds until {Until}, so use those legions elsewhere until then.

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
That leaves {Guard} in {P}, and it could then fall with a chance of {C}. Send fewer, or fill it on the same turn.
@raa
{P} keeps {Guard}, and falls with a chance of {C}. Send fewer.
""";
}
