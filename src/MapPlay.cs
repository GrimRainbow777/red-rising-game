using Godot;
using RedRising.Rules;
using Remark = RedRising.Rules.Aside;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Plays back a resolved turn: the camera visits the provinces where something important happened, the HC tells of it as a broadcast around the living map (HcLive.cs), and an effect shows it.
/// Until its effect a province keeps the owner it had before. Every way out of the playback leads through Finish, which calls the caller back once.
/// </summary>
public partial class MapStage
{
    /// <summary>One happening on the program. Change is the owner of the province before it, if it changes hands.</summary>
    sealed record Act(Happening What, float Weight, bool Placed, int? Before)
    {
        /// <summary>The film that tells this act (MapFilm.cs), instead of a picture on the map.</summary>
        public Film? Reels { get; init; } public bool Film => Reels != null;
        public World? World => Placed ? Lore.Regions[What.Region].World : null;
        /// <summary>True for a battle that fleets decide: over a moon or station, or against an enemy from another world.</summary>
        public bool Space => What.Kind == HappeningKind.Battle && (Lore.Regions[What.Region].Satellite || Lore.Crosses(What.From, What.Region)) || What.Kind == HappeningKind.Fleet && What.Defender >= 0;
        /// <summary>Whether an Iron Rain fell. Nobody can land on a station, so there the fleets fight.</summary>
        public bool Rain => What.Kind == HappeningKind.IronRain && !MapStation.Orbital(What.Region);
        /// <summary>What the Politico says about it, if it means something for the player.</summary>
        public Remark? Word { get; init; }
        /// <summary>The time that somebody needs to read what the HC and the Politico say about it, in seconds. An act may take longer than its effects need, and then the end of them stays on the map.</summary>
        public float Reading { get; init; }
        /// <summary>Wars between two others are shown faster than the player's own.</summary>
        public float Pace => Weight < 60 ? 1.4f : 1;
        /// <summary>How long it runs and when the new owner appears, at a pace of 1.</summary>
        public float Length => Reels != null ? Lead + Reels.Length + MathF.Max(2.6f, Reading) : MathF.Max(Reading * Pace, What.Kind switch { HappeningKind.IronRain => 3.9f, HappeningKind.Battle => Space ? 2.9f : 1.75f, HappeningKind.Uprising => What.Mood == Uprising.None ? 1.6f : 2.1f, HappeningKind.Fleet => 1.9f, HappeningKind.Base => What.Detail.EndsWith("city") ? 3.2f : 2.5f, HappeningKind.Docks => 2.2f, HappeningKind.Claimed => 1.35f, HappeningKind.WorldTaken => 1.2f, HappeningKind.Joined => 1.1f, HappeningKind.Triumph or HappeningKind.Hostage => 2.4f, HappeningKind.Praetorians or HappeningKind.Screens or HappeningKind.Mines or HappeningKind.Truth => 2.2f, HappeningKind.Oath => 1.8f, _ => 1.4f });
        public float Turn => Reels != null ? Lead + Reels.Length + .12f : What.Kind switch { HappeningKind.IronRain => 2.65f, HappeningKind.Battle => Space ? 1.95f : .85f, HappeningKind.Uprising => .60f, _ => .28f };
    }
    /// <summary>Asks the Politico what a happening means for the player.</summary>
    public Func<Happening, Remark?> Word = _ => null; public Action<Remark> Heard = _ => { }; const int Asides = 2;   // so many acts at most are only shown because the Politico has a word to say about them
    const float Budget = 17;   // seconds for what happens on the map, with the words that go with it
    const float Lead = .75f, Travel = .42f, Crossing = .90f, Hurry = .74f;
    readonly Queue<Act> program = []; Act? act; float actTime, travel, shake, lean, noted; bool arrived, turned, heard; int unseen; Action? after; Act? peak; World? home; Stay homeAt; bool seized;   // seized: the player has moved the map, and it is theirs until this replay is over
    readonly List<Drop> drops = []; HcLive live = null!; int told; Layer sparks = null!, crests = null!;
    /// <summary>One starshell or pod of an Iron Rain: where it lands, when, and how long it falls.</summary>
    readonly record struct Drop(double Lat, double Lon, Vector2 Spot, float At, float Fall, float Size, int Seed);

#if DEBUG
    /// <summary>What the replay that has just begun will show, and for how many seconds.</summary>
    public string Program4Test { get { var all = program.ToList(); if (act != null) all.Insert(0, act); return $"{all.Sum(a => a.Length / a.Pace + (a.Placed ? Travel : .15f)) + Math.Max(0, all.Where(a => a.World != null).Select(a => a.World).Distinct().Count() - 1) * Crossing:0.0} s: {string.Join(", ", all.Select(a => $"{a.What.Kind}{(a.Film ? " (film)" : "")} {a.Weight:0}"))}, {unseen} unseen"; } }
#endif
    /// <summary>True while the last turn is being played back.</summary>
    public bool Playing => after != null;

    void MakeStage()
    {
        Ships.Preload();
        sparks = new Layer { Paint = DrawAct, MouseFilter = MouseFilterEnum.Ignore, Material = MapArt.Material("effect"), Visible = false }; crests = new Layer { Paint = DrawCrest, Sheet = true, MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps, Visible = false };
        foreach (var l in new[] { sparks, crests }) { AddChild(l); l.SetAnchorsPreset(LayoutPreset.FullRect); } AddChild(dark = new ColorRect { MouseFilter = MouseFilterEnum.Ignore, Visible = false }); dark.SetAnchorsPreset(LayoutPreset.FullRect); frame = this.Add(new FilmFrame { Aired = true, ZIndex = 0 }).Fill(); frame.OffsetLeft = frame.OffsetTop = HcLive.Rim; frame.OffsetRight = frame.OffsetBottom = -HcLive.Rim; AddChild(tip = new MapTip()); AddChild(live = new HcLive());
    }

    /// <summary>
    /// Shows what happened last turn on the map, one important thing after another, then calls then. A click or key skips the rest.
    /// Then is called exactly once, also when there is nothing to show, when the map is hidden or when the screen closes halfway.
    /// </summary>
    public void Play(IReadOnlyList<Happening> what, Action then)
    {
        Skip(); if (View == null || showcase || !IsVisibleInTree()) { then(); return; }
        var chosen = Choose(what); if (chosen.Count == 0) { then(); return; } foreach (var a in chosen) a.Reels?.Reels[0].Ready();
        after = then; heard = false; home = Current; homeAt = Here; seized = false; peak = Peak(chosen); unseen = what.Count - chosen.Count; foreach (var a in chosen) program.Enqueue(a);
        foreach (var a in chosen) if (a.Before is { } o) was.TryAdd(a.What.Region, o);
        hover = Hot.None; LetGo(); if (!Settings.Steady) { framed = -1; if (Current == null) Return(default); else if (Pan != default) { panning = true; panX.To = panY.To = 0; } } PaintOwners(); live.Begin(View, chosen.Count); told = -1; NextAct(); travel -= live.Before;   // the camera sets out while the sign of the HC still stands on the screen
    }
    /// <summary>Ends the playback at once and shows how things stand now.</summary>
    public void Skip() { if (Playing) Finish(true); }
    public override void _ExitTree() { Mute(); MapArt.Collect(); if (after is { } then) { after = null; act = null; program.Clear(); was.Clear(); then(); } }

    // ------------------------------------------------------------ what is worth showing

    /// <summary>How much a happening matters to this player, from 0 to 100. Below 30 it is left to the news.</summary>
    float WeightOf(Happening h)
    {
        int me = View!.Seat; bool mine = h.Attacker == me, hit = h.Defender == me, here = h.Region >= 0 && Lore.Regions[h.Region].World == Current, close = h.Region >= 0 && View.Borders(h.Region);
        float base0 = h.Kind switch
        {
            HappeningKind.Battle or HappeningKind.IronRain => hit ? 95 : mine ? 90 : !here ? 0 : close ? 42 : 34,   // nobody flies to another world for the war of two others
            HappeningKind.Uprising => hit ? 88 : here && close && h.Success ? 32 : 0,
            HappeningKind.Claimed => h.Success ? 98 : 84, HappeningKind.Betrayal => hit ? 92 : mine ? 74 : 0, HappeningKind.WarDeclared => hit ? 89 : mine ? 70 : 0, HappeningKind.Duel => hit || mine ? 78 : 0, HappeningKind.Truce => hit || mine ? 72 : 0,
            HappeningKind.Joined => mine ? 76 : close && here ? 31 : 0, HappeningKind.WorldTaken => mine ? 80 : 60, HappeningKind.Fallen => 66, HappeningKind.Base => mine ? 82 : hit ? 90 : h.Attacker == Region.Rebels ? 60 : 50, HappeningKind.Docks => hit ? 80 : mine ? 45 : 0, HappeningKind.Fleet => hit || h.Defender >= 0 && mine ? 79 : mine ? 46 : here && h.Success && View.Mine.Any(r => Lore.Regions[r.Id].World == Current) ? 36 : 0,
            HappeningKind.Triumph => mine ? 96 : here ? 44 : 0, HappeningKind.Praetorians => hit ? 93 : mine ? 91 : 54, HappeningKind.Screens => hit ? 77 : mine ? 62 : 0, HappeningKind.Mines => hit ? 86 : mine ? 70 : here ? 33 : 0, HappeningKind.Hostage => hit || mine ? 75 : 0, HappeningKind.Truth => hit ? 84 : mine ? 75 : here ? 33 : 0, HappeningKind.Oath => mine ? 73 : 0, _ => 0,
        };
        return base0 == 0 ? 0 : Math.Min(100, base0 + (h.Kind == HappeningKind.IronRain ? 4 : 0) + (hit && h.Success ? 2 : 0));
    }
    /// <summary>
    /// Picks the most important happenings that fit into the time, and puts them in order: world by world, so that the camera never jumps back and forth.
    /// The world where the view will stay comes last. The end of a House is told after the battle that brought it.
    /// </summary>
    List<Act> Choose(IReadOnlyList<Happening> what)
    {
        List<Act> all = [], extra = [];
        foreach (var told in what)
        {
            // What the docks do to several other Houses is one story on the HC, and it is told once.
            if (told.Kind == HappeningKind.Docks && told.Defender >= 0 && told.Defender != View!.Seat && all.Any(a => a.What.Kind == HappeningKind.Docks && a.What.Success == told.Success && a.What.Defender != View.Seat)) continue;
            var h = Homed(told);
            // A steady map does not fly to another world. What happened there is only told.
            bool placed = !(Settings.Steady && h.Region >= 0 && Lore.Regions[h.Region].World != Current) && h.Region >= 0 && h.Region < View!.Regions.Count && h.Kind is HappeningKind.Battle or HappeningKind.IronRain or HappeningKind.Uprising or HappeningKind.Joined or HappeningKind.Claimed or HappeningKind.WorldTaken or HappeningKind.Fleet or HappeningKind.Base or HappeningKind.Docks or >= HappeningKind.Triumph;
            bool changes = placed && h.Success && h.Kind is HappeningKind.Battle or HappeningKind.IronRain or HappeningKind.Uprising or HappeningKind.Joined && h.Mood is Uprising.None or Uprising.Massacre; var word = Word(told); float own = WeightOf(h), weight = Math.Max(own, word?.Weight switch { null => 0, Weight.Critical => 68, Weight.Warning => 56, _ => 34 }); if (weight < 30) continue;
            var a = new Act(h, weight, placed, changes ? h.Defender : null) { Reading = HcLive.Reading(View!, told, word), Word = word }; all.Add(a); if (own < 30) extra.Add(a);
        }
        foreach (var a in extra.OrderByDescending(a => a.Weight).Skip(Asides)) all.Remove(a);
        // One film in each turn is enough, or somebody has to sit still for too long: a Triumph, or else a duel, or else the greatest battle of the player. Whoever wants the ceremony before every Iron Rain gets that one first. Everything else stays on the map.
        if (Retold) { if (View!.Me.RainReady > 0) blessed.Add(View.Seat); }
        else foreach (int i in Enumerable.Range(0, all.Count).Where(i => all[i].Weight >= 60 && Rank(all[i]) > 0).OrderByDescending(i => Rank(all[i]))) if (Screened(all[i], out var scene) && Script(all[i].What) is { } script) { if (screened!.Add(scene)) Settings.Filmed(Match, screened); all[i] = all[i] with { Reels = script }; break; }
        float Rank(Act a) => a.What.Kind switch { HappeningKind.IronRain when Settings.Rite == Ceremony.Always && a.What.Attacker == View!.Seat => 500 + a.Weight, HappeningKind.Triumph => 400, HappeningKind.Duel => 300, HappeningKind.IronRain => 120 + a.Weight, HappeningKind.Battle or HappeningKind.Fleet when a.Space => a.Weight, _ => 0 };
        // The film is always shown. The longer it is, the less is shown beside it.
        var chosen = all.Where(a => a.Film).ToList(); float most = chosen is [var film] ? Math.Clamp(Budget + 14 - film.Length, 3, Budget - 4) : Budget;
        foreach (var a in all.OrderByDescending(a => a.Weight)) if (!a.Film) { chosen.Add(a); if (Time(chosen) > most) chosen.Remove(a); }
        if (chosen.Count == 0) return chosen;
        // A province can change hands twice in one turn. If only one of the two fits, the owner before it is still the right one to start from.
        var last = Peak(chosen)?.World ?? Current; int Order(Act a) => a.What.Kind == HappeningKind.Fallen ? 4 : a.World is not { } w ? 0 : w == last ? 3 : w == Current ? 1 : 2;
        return chosen.OrderBy(Order).ThenBy(a => a.World).ThenBy(a => all.IndexOf(a)).ToList();

        float Time(List<Act> some)
        {
            // One flight to every other world, and one back if the last thing to see happened on this one.
            int flights = some.Where(a => a.World != null && a.World != Current).Select(a => a.World).Distinct().Count(); if (flights > 0 && some.Any(a => a.World == Current) && (Peak(some)?.World ?? Current) == Current) flights++;
            return some.Sum(a => (a.Film ? 0 : a.Length / a.Pace) + (a.Placed ? Travel : .15f)) + flights * (Crossing - Travel);
        }
    }

    /// <summary>The match on the map, and the scenes that each player has already seen as a film in it.</summary>
    public string Match = ""; HashSet<string>? screened;
    /// <summary>
    /// Whether this one becomes a film. The same scene again and again only keeps the player from the map, so by default each kind is filmed once in a match.
    /// An Iron Rain that takes the throne and the death of one's own champion are never routine. Whoever wants the ceremony before every Iron Rain gets it every time.
    /// </summary>
    bool Screened(Act a, out string key)
    {
        var h = a.What; int me = View!.Seat; bool rite = h.Kind == HappeningKind.IronRain && h.Attacker == me && Settings.Rite == Ceremony.Always; if (Settings.Show == Films.Never) { key = ""; return false; }
        screened ??= Settings.Filmed(Match); key = $"{me} {h.Kind}" + h.Kind switch { HappeningKind.IronRain => h.Attacker == me ? " ours" : "", HappeningKind.Fleet => " " + h.Detail.Split(' ')[0], HappeningKind.Battle => a.Space ? " space" : "", HappeningKind.Duel => h.Detail.EndsWith("death") ? " death" : "", _ => "" }; key = key.ToLowerInvariant();
        bool great = h.Region == View.Throne && h.Success && h.Kind == HappeningKind.IronRain || h.Kind == HappeningKind.Duel && h.Detail.EndsWith("death") && (h.Success ? h.Defender : h.Attacker) == me;
        return !screened.Contains(key) || rite || great || Settings.Show == Films.Always;
    }

    /// <summary>The most important thing that happened to the player. The view stays there. What others did among themselves is no reason to leave the player far from home.</summary>
    Act? Peak(List<Act> some) => some.Where(a => !(a.What.Kind == HappeningKind.Fleet && a.What.Defender < 0)).Where(a => a.What.Attacker == View!.Seat || a.What.Defender == View.Seat || a.What.Kind == HappeningKind.Claimed).MaxBy(a => a.Weight);

    // ------------------------------------------------------------ the run

    bool Steady => Settings.Steady || seized;
    /// <summary>So many seconds a word of the Politico has to stand beside the HC before it counts as heard.</summary>
    const float Reads = 1.5f;
    void NextAct()
    {
        if (!program.TryDequeue(out act)) { Finish(false); return; }
        EndFilm(); arrived = turned = false; actTime = travel = waited = 0; reel = -1; drops.Clear(); told++; if (story != null) { story.Stop(.25f, true); story = null; } live.Tell(act.What, act.Film, act.Word); noted = 0;   // a film does not begin with its end
        if (seized && act.World != Current) act = act with { Placed = false };   // nobody pulls the map out of the player's hand
        if (act.Placed && !Steady) { if (act.What.Kind is HappeningKind.WorldTaken or HappeningKind.Fleet) { if (Current != act.World) Go(act.World, to: Facing(act.World!.Value) with { Near = 0, Shift = default }); } else { lean = act.What.Kind == HappeningKind.IronRain && !act.Film && !Flat ? .40f : 0; Aim(act.What.Region, told: true); lean = 0; } } dirty = true;
    }
    void Direct(float dt)
    {
        shake = Math.Max(0, shake - dt * 1.6f); dusk = MapGeo.Damp(dusk, act == null || !arrived || Afar || act.Length - actTime < .25f ? 0 : act.Film ? .30f : act.What.Kind switch { HappeningKind.IronRain => .60f, HappeningKind.Battle => act.Space ? .30f : .16f, HappeningKind.Claimed => .42f, HappeningKind.Uprising => act.What.Mood == Uprising.Strike ? .55f : .34f, HappeningKind.Base => .40f, HappeningKind.Docks or HappeningKind.Praetorians or HappeningKind.Hostage or HappeningKind.Truth => .30f, HappeningKind.Screens or HappeningKind.Mines or HappeningKind.Oath => .38f, _ => 0 }, 9, dt); if (act == null) { blaze.W = MapGeo.Damp(blaze.W, 0, 5, dt); return; }
        // The way to a film can be long, and nobody should look at a silent map. Whoever skips the film on the way hears at once how it ended.
        if (act.Film && !filming && reel < 0) { if (actTime >= Lead + act.Reels!.Length - .01f) live.Outcome(); else if (act.Reels.Reels[0].Words(0) is var (head, text)) live.Caption(head ?? "", text ?? "", 0); }
        // Whoever skips a word at once has not heard it, and then it still comes on the card.
        if (act.Word is { } word && noted < Reads && !(act.Film && actTime < Lead + act.Reels!.Length - .01f) && (noted += dt) >= Reads) Heard(word);
        if (!arrived)
        {
            travel += dt; if (travel > 5) { NextAct(); return; }   // whatever keeps the camera, the player must not wait for it
            if (trip != null || act.Placed && Current != act.World || travel < (act.Placed ? Travel : .15f) || act.Placed && surface && ids == null && travel < 3) return;
            arrived = true; if (act.What.Kind == HappeningKind.IronRain && !act.Film && !Afar) Arm(act.What); Sound(act);
            if (act.Placed && !Steady) ZoomTo = Flat || !surface || Lore.Regions[act.What.Region].Satellite || act.What.Kind is HappeningKind.WorldTaken or HappeningKind.Fleet ? 1 : act.What.Kind == HappeningKind.IronRain ? 1.55f : 1.25f;
        }
        actTime += dt * act.Pace; live.Clock(told, actTime / act.Length); story?.Go(actTime); if (act.Film) RunFilm(dt); if (!turned && actTime >= act.Turn) Change(); Burn(dt); if (actTime >= act.Length) NextAct();
    }
    /// <summary>Whether the running act is an Iron Rain on a world that is not on the screen, because the camera stays where it is. Then nothing burns here.</summary>
    bool Afar => act is { What.Kind: HappeningKind.IronRain, Film: false, Placed: false };
    /// <summary>The province of the running act goes over to its new owner.</summary>
    void Change()
    {
        turned = true; if (act!.Before == null) return; SoundOwner(act); int region = act.What.Region;
        // It may change hands again later in the program.
        if (program.FirstOrDefault(a => a.Before != null && a.What.Region == region) is { } next) was[region] = next.Before!.Value; else was.Remove(region);
        if (Lore.Regions[region].Satellite) { if (sats.Find(s => s.Region == region) is { } moon) moon.Flash = 1; } else { spreading = region; spreadTo = ReachOf(region) * 1.15f + MapGeo.Rad(Realm.Deep); spread = 0; }
        PaintOwners(); dirty = true;
    }
    /// <summary>The only way out. The view stays with the most important happening, or goes back to where the player was when they had seen enough.</summary>
    void Finish(bool cut)
    {
        if (story != null) { story.Stop(cut ? .15f : .5f, !cut); story = null; } EndFilm(cut); var then = after!; var best = peak; after = null; act = null; peak = null; program.Clear(); drops.Clear(); was.Clear(); shake = 0; if (cut) { spreading = -1; turnover = 1; blaze.W = 0; } PaintOwners();
        Unseen = cut ? 0 : unseen; live.End(cut, Small);
        bool back = cut || best?.World == null, there = Current == home; if (!seized) LetGo(); if (!there) kept[Page(home)] = homeAt;
        if (!seized)
        {
            if (back && there) Return(homeAt); else if (back) Go(home); else if (best is { Placed: true } && best.What.Kind is not (HappeningKind.WorldTaken or HappeningKind.Fleet) && Current == best.World && !Settings.Steady) Aim(best.What.Region, told: true);
            if (!back) zoom.To = there ? homeAt.Near : 0;
        }
        seized = false; dirty = true; then();
    }

    /// <summary>Takes the frame of the HC away, because something more important opens over it.</summary>
    public void Hush() => live.Hush();
    /// <summary>How many stories of the last turn the replay has left out, and where the small HC hangs, into which the broadcast draws back at its end.</summary>
    public int Unseen { get; private set; } public Rect2? Small;

    /// <summary>While the turn is played back every click and key belongs to it, wherever the pointer is. A click skips. Dragging, the wheel and the keys that steer take over the camera instead, and the replay goes on.</summary>
    public override void _Input(InputEvent e)
    {
        if (!Playing) return; bool film = act is { Film: true } && actTime < Lead + act.Reels!.Length - .01f;   // in a film, and on the way to it, a click ends only the film, so that the player still sees on the map what came of it
        void Next() { if (film) NextReel(); else Skip(); }
        if (e is InputEventMouse m) mouse = m.Position;
        if (e is InputEventMouseMotion && grip != Grip.None) { GetViewport().SetInputAsHandled(); Move(); }
        else if (e is InputEventMouseButton { Pressed: false } up) { if (!down.Contains(up.ButtonIndex)) return; GetViewport().SetInputAsHandled(); if (Release(up.ButtonIndex)) Next(); }
        else if (e is InputEventMouseButton b)
        {
            GetViewport().SetInputAsHandled(); if (b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown && !filming) Wheel(b); if (b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown or MouseButton.WheelLeft or MouseButton.WheelRight) return; if (grip != Grip.None) { Press(b.ButtonIndex); return; }
            // The second half of a double click on End turn comes when the replay is already there, and does not mean it.
            bool late = b.DoubleClick && !heard; heard = true; if (late) return; if (filming) Next(); else Press(b.ButtonIndex);
        }
        else if (e is InputEventKey { Pressed: true } k)
        {
            // A key that is held down repeats itself. It skips one thing and not everything after it, or whoever ends the turn with Enter would never see the replay.
            if (k.Echo) { GetViewport().SetInputAsHandled(); return; }
            // Other keys skip too, but then still do what they always do. In a film they only end the film, or a window would open while the replay goes on behind it.
            if (k.Keycode is Key.F11 or Key.Alt or Key.Shift or Key.Ctrl or Key.Meta) return; if (!filming && Steering && Steers(k.Keycode)) { GetViewport().SetInputAsHandled(); Tap(k.Keycode); return; } if (film || k.Keycode is Key.Space or Key.Escape or Key.Enter or Key.KpEnter) GetViewport().SetInputAsHandled(); Next();
        }
    }
    /// <summary>How loud the marker of a province may be. During an Iron Rain everything but the target falls back.</summary>
    float Loud(int region) => act is { What.Kind: HappeningKind.IronRain, Film: false } && arrived && !Afar && region != act.What.Region ? .30f : 1;

    readonly Rect2[] aired = new Rect2[3];
    /// <summary>
    /// The HC covers a part of the map, and a name that is cut in half looks like a mistake. So the marks step out from behind its plate, and one that has no room beside it goes until the plate is gone.
    /// What covers them grows and shrinks from below, so that they glide out of its way and back.
    /// </summary>
    void Air(float dt)
    {
        var (plate, person, note) = Playing ? live.Covers : default; Cover(0, plate); Cover(1, person); Cover(2, note);
        void Cover(int i, Rect2 to)
        {
            var was = aired[i]; bool on = to.Size.Y > 0; if (!on && was.Size.Y <= 0) return; to.Position += Origin; float foot = on ? to.End.Y : was.End.Y, high = MapGeo.Damp(was.Size.Y, on ? to.Size.Y : 0, 9, dt), wide = !on ? was.Size.X : was.Size.Y <= 0 ? to.Size.X : MapGeo.Damp(was.Size.X, to.Size.X, 9, dt); if (high < 1 && !on) high = 0;
            aired[i] = new((on ? to : was).Position.X, foot - high, wide, high); if (aired[i] != was) dirty = true;
        }
    }
    /// <summary>How much of the words or the badge of a mark lies behind the HC: from a small piece on it falls back, and one that is half hidden is gone.</summary>
    float Covered(Mark m)
    {
        float most = 0; var (badge, words) = Boxes(m); foreach (var a in aired) if (a.Size.Y > 0) most = Math.Max(most, Math.Max(words.Intersection(a).Area / words.Area, badge.Intersection(a).Area / badge.Area)); return MapGeo.Smooth(.08f, .40f, most);
    }

    // ------------------------------------------------------------ effects

    enum Fx { Flash, Ring, Sparks, Rays, Pulse, Wave, Shield, Column, Shade }
    static void Put(Layer l, Fx kind, Vector2 mid, float radius, Color tint, float time, int seed = 0) => Put(l, kind, mid, new Vector2(radius, 0), new Vector2(0, radius), tint, time, seed);
    static void Put(Layer l, Fx kind, Vector2 mid, Vector2 x, Vector2 y, Color tint, float time, int seed = 0) { if (time > 0 && time < 1 || kind is Fx.Column or Fx.Shade) l.Quad(mid, x, y, new Color(tint.R, tint.G, tint.B, Math.Clamp(time, 0, 1)), new Vector2((int)kind * 4, seed * 4)); }
    static float Part(float t, float from, float length) => (t - from) / length;

    /// <summary>The middle of the province on the canvas, how large an effect there may be, and how flat the ground lies there.</summary>
    bool Target(int region, out Vector2 at, out float size, out Vector2 x, out Vector2 y)
    {
        x = Vector2.Right; y = Vector2.Down; size = 100; at = default; var r = Lore.Regions[region]; if (face != r.World || built != r.World) return false;
        if (r.Satellite) { if (sats.Find(s => s.Region == region) is not { } s) return false; at = s.At; size = s.Unit * s.Extent * 1.7f; return true; }
        if (!Project(MapGeo.Rad(r.Lat), Meridian(r), 0, out at, out float vis) || vis < .05f) return false; size = Math.Clamp(DiscSize * .55f, 90, 300);
        // On a globe a ring on the ground looks like an ellipse near the edge.
        turn.Place(MapGeo.Rad(r.Lat), Meridian(r), 0, out _, out var up); var lean = new Vector2(up.X, -up.Y); if (lean.Length() < .05f) return true; y = lean.Normalized(); x = new(-y.Y, y.X); y *= Math.Max(up.Z, .35f); return true;
    }
    Color SideColor(int side) => side == Region.Rebels ? Ui.RebelRed : side == Region.Minor ? Ui.Neutral : OwnerColor(side);

    void DrawAct(Layer l)
    {
        if (act == null || !arrived || !act.Placed || Flying) return; var h = act.What; float t = actTime; var mine = SideColor(h.Attacker); var theirs = SideColor(h.Defender);
        if (act.Film && (t = t - act.Turn + .05f) < 0) return;
        if (h.Kind == HappeningKind.WorldTaken) { float R = DiscSize; for (int i = 0; i < 3; i++) Put(l, i == 0 ? Fx.Wave : Fx.Ring, Disc, R * (i == 0 ? 1.1f : 1.75f), i == 0 ? mine.Darkened(.45f) : mine, Part(t, i * .2f, .95f - .1f * i)); return; }
        if (h.Kind == HappeningKind.Fleet)
        {
            // The sign of the House appears when its fleet has come to rest.
            int n = built == act.World ? FleetsOver(act.World!.Value).IndexOf(h.Attacker) : -1; if (n >= 0 && !act.Film && Haven(n, havens.Count) is var (dock, k)) Put(l, Fx.Ring, dock, 105 * k, mine, Part(t, 1.0f, .8f)); return;
        }
        if (!Target(h.Region, out var at, out float size, out var x, out var y)) return;
        if (act.Film)
        {
            // What came of it: the new color runs over the land, or the shield that held.
            if (h.Kind is HappeningKind.Fleet or HappeningKind.Triumph) return; if (!h.Success) { Put(l, Fx.Shield, at, x * size * .82f, y * size * .82f, theirs, Part(t, .1f, 1.1f)); return; }
            Put(l, Fx.Wave, at, x * size * 1.25f, y * size * 1.25f, mine, Part(t, 0, 1)); Put(l, Fx.Ring, at, x * size, y * size, mine, Part(t, 0, .85f)); if (act.Rain) { Put(l, Fx.Flash, at, x * size * .7f, y * size * .7f, new("ff9a50"), Part(t, -.1f, 1.3f)); Put(l, Fx.Sparks, at, size, new("ffa050"), Part(t, 0, 1), 5); } return;
        }
        switch (h.Kind)
        {
            case HappeningKind.Battle when act.Space:
                // The fleets themselves are in MapBattle.cs. Here is only the wave that brings the new color, or the shield that held.
                if (h.Success) { Put(l, Fx.Wave, at, x * size * 1.25f, y * size * 1.25f, mine, Part(t, act.Turn, .85f)); Put(l, Fx.Ring, at, x * size, y * size, mine, Part(t, act.Turn, .75f)); } else Put(l, Fx.Shield, at, x * size * .82f, y * size * .82f, theirs, Part(t, act.Turn - .1f, .95f)); break;
            case HappeningKind.Battle:
                Columns(l, h, at, mine, t); Put(l, Fx.Ring, at, x * size, y * size, mine, Part(t, .72f, .75f)); Put(l, Fx.Flash, at, x * size * .8f, y * size * .8f, mine.Lerp(new Color("ffc080"), .5f), Part(t, .70f, .40f));
                for (int i = 0; i < 4; i++) Put(l, Fx.Sparks, at + Vector2.FromAngle(i * 2.4f + h.Region) * size * (i == 0 ? 0 : .16f + .05f * i), size * (i == 0 ? 1 : .5f), i % 2 == 0 ? mine : theirs, Part(t, .66f + i * .09f, .66f), i + 1);
                if (!h.Success) Put(l, Fx.Shield, at, x * size * .82f, y * size * .82f, theirs, Part(t, .80f, .90f)); break;
            case HappeningKind.IronRain: Falling(l, h, at, size, x, y, t); break;
            case HappeningKind.Uprising when h.Mood == Uprising.Strike: Shade(l, at, t); break;
            case HappeningKind.Uprising when h.Mood == Uprising.Raid: Put(l, Fx.Ring, at, x * size * .8f, y * size * .8f, Ui.RebelRed, Part(t, .72f, .8f)); Put(l, Fx.Sparks, at, size * .6f, new("ffa050"), Part(t, .78f, .7f), 3); if (!h.Success) Put(l, Fx.Shield, at, x * size * .7f, y * size * .7f, theirs, Part(t, .95f, .95f)); break;
            case >= HappeningKind.Triumph: DrawDeed(l, h, at, size, x, y, t); break;
            case HappeningKind.Base when h.Detail.StartsWith("terms"): Put(l, Fx.Ring, at, x * size * .7f, y * size * .7f, mine, Part(t, .75f, .9f)); break;
            case HappeningKind.Base when h.Detail.EndsWith("city") || h.Detail == "bomb": DrawHidden(l, h, at, size, x, y, t); break;
            case HappeningKind.Base: Put(l, Fx.Ring, at, x * size, y * size, new("ff8a40"), Part(t, 1.02f, .9f)); Put(l, Fx.Flash, at, x * size * .8f, y * size * .8f, new("ff9a50"), Part(t, 1.0f, .7f)); Put(l, Fx.Sparks, at, size, new("ffa050"), Part(t, 1.04f, 1), 5); break;
            case HappeningKind.Uprising:
                Put(l, Fx.Pulse, at, x * size * 1.15f, y * size * 1.15f, Ui.RebelRed, Part(t, 0, 1.6f)); if (h.Success) Put(l, Fx.Sparks, at, size * .8f, Ui.RebelRed, Part(t, .58f, .8f), 3); else Put(l, Fx.Shield, at, x * size * .7f, y * size * .7f, theirs, Part(t, .62f, .9f)); Shade(l, at, t); break;
            case HappeningKind.Joined: for (int i = 0; i < 2; i++) Put(l, Fx.Wave, at, x * size * 1.15f, y * size * 1.15f, mine, Part(t, i * .24f, .84f)); break;
            case HappeningKind.Claimed: if (h.Success) Put(l, Fx.Rays, at - new Vector2(0, Over), size * 1.5f, mine.Lerp(Crown, .15f), Part(t, 0, 1.35f), 2); else Put(l, Fx.Ring, at, x * size, y * size, Ui.Dim, Part(t, .45f, .6f)); Shade(l, at, t); break;
        }
    }
    void Shade(Layer l, Vector2 at, float t) => Put(l, Fx.Shade, at - new Vector2(0, Over), 84, Colors.Black, Math.Min(Part(t, 0, .15f), Part(act!.Length - t, 0, .25f)));

    /// <summary>Three columns that set out side by side and meet at the target, or one from each province if several attack together.</summary>
    void Columns(Layer l, Happening h, Vector2 at, Color tint, float t)
    {
        float go = MapGeo.Ease(Part(t, 0, .70f)), on = 1 - MapGeo.Smooth(.72f, 1.05f, t); if (on <= 0) return; Span<Vector2> roads = stackalloc Vector2[way.Length], parts = stackalloc Vector2[way.Length];
        foreach (int start in h.Origins())
        {
            int n = start >= 0 && Lore.Regions[start].World == Current ? Path(start, h.Region, .15f, .12f) : 0; if (n <= 2 || fade[0] <= .02f) continue;
            Curve(n); for (int i = 0; i < n; i++) way[i] += (at - way[n - 1]) * i / (n - 1f); var road = roads[..n]; var part = parts[..n]; var d = way[n - 1] - way[0]; float len = d.Length(); var side = new Vector2(-d.Y, d.X) / Math.Max(len, 1);
            int wide = h.Also != 0 ? 0 : 1; for (int k = -wide; k <= wide; k++)
            {
                for (int i = 0; i < n; i++) { float u = i / (n - 1f); road[i] = way[i] + side * (k * Math.Min(len * .17f, 46) * MathF.Sin(MathF.PI * MathF.Pow(u, .7f)) * (1 - u * .5f)); }
                float head = Math.Clamp(go * 1.05f - Math.Abs(k) * .05f, 0, 1), tail = Math.Max(0, head - .72f); if (head - tail < .06f) continue; float long0 = 0; for (int i = 0; i < n; i++) { part[i] = Along(road, tail + (head - tail) * i / (n - 1f)); if (i > 0) long0 += part[i].DistanceTo(part[i - 1]); }
                l.Strip(part, 13, new Color(tint.R, tint.G, tint.B, on), (int)Fx.Column * 4, (int)(long0 / 4) * 4);
            }
        }
    }
    static Vector2 Along(ReadOnlySpan<Vector2> road, float t) { float at = Math.Clamp(t, 0, 1) * (road.Length - 1); int i = Math.Min((int)at, road.Length - 2); return road[i].Lerp(road[i + 1], at - i); }

    /// <summary>Gives every ship of an Iron Rain its landing place somewhere in the province.</summary>
    void Arm(Happening h)
    {
        var rng = new Random(h.Region * 31 + h.Turn); float N() => (float)rng.NextDouble(); var r = Lore.Regions[h.Region]; double la = MapGeo.Rad(r.Lat), lo = Meridian(r), wide = r.Satellite ? 0 : Math.Min(ReachOf(h.Region), .75f);
        for (int i = 0; i < 260; i++)
        {
            double a = la, b = lo; var spot = Vector2.FromAngle(N() * MathF.Tau) * MathF.Sqrt(N());
            for (int k = 0; k < 6; k++) { float d = MathF.Pow(N(), .7f) * (float)wide, way = N() * MathF.Tau; a = Math.Clamp(la + d * MathF.Sin(way), -1.4, 1.4); b = lo + d * MathF.Cos(way) / Math.Max(Math.Cos(a), .3); if (r.Satellite || Ground(a, b) == h.Region) break; a = la; b = lo; }
            // A few large ones close to the player, many small ones far away.
            float size = i % 11 == 0 ? 1.3f + N() * .8f : .28f + .8f * MathF.Pow(N(), 2); drops.Add(new(a, b, spot, 1.20f + 2.05f * MathF.Pow(N(), .8f), .75f + .45f * N(), size, i));
        }
    }
    void Falling(Layer l, Happening h, Vector2 at, float size, Vector2 x, Vector2 y, float t)
    {
        bool moon = Lore.Regions[h.Region].Satellite; float over = MapGeo.Smooth(0, .25f, act!.Length - t);
        foreach (var d in drops)
        {
            Vector2 to = at + d.Spot * size * .42f; if (!moon && !Project(d.Lat, d.Lon, 0, out to, out _)) continue; float hit = Part(t, d.At, .16f + .16f * d.Size); if (hit <= 0) continue;
            // What falls is in MapBattle.cs. On the ground stay a flash, a flat ring of dust, and an ember that goes on burning.
            Put(l, Fx.Flash, to, 17 + 16 * d.Size, new("ffa050"), hit); Put(l, Fx.Flash, to, x * (9 + 15 * d.Size), y * (9 + 15 * d.Size), new Color(1, .34f, .08f) * over, Part(t, d.At, 1.3f)); if (d.Size > 1.2f) Put(l, Fx.Ring, to, x * 40 * d.Size, y * 40 * d.Size, new Color(.75f, .34f, .14f), hit * .8f); if (d.Size > 1.4f) Put(l, Fx.Sparks, to, 48 * d.Size, new("ff8a3c"), Part(t, d.At, .5f), d.Seed);
        }
        Put(l, Fx.Ring, at, x * size * 1.35f, y * size * 1.35f, new Color(.85f, .52f, .24f), Part(t, act.Turn, .8f)); Put(l, Fx.Flash, at, x * size * .95f, y * size * .95f, new("ff9a50"), Part(t, act.Turn - .03f, .6f)); Put(l, Fx.Sparks, at, size * 1.1f, new("ffa050"), Part(t, act.Turn, .8f), 5); if (!h.Success) Put(l, Fx.Shield, at, x * size * .9f, y * size * .9f, SideColor(h.Defender), Part(t, act.Turn, .9f));
    }
    /// <summary>The light on the ground below an Iron Rain, and the shaking of its impacts.</summary>
    void Burn(float dt)
    {
        float to = 0; if (act is { What.Kind: HappeningKind.IronRain, Film: false } && arrived && !Afar)
        {
            var r = Lore.Regions[act.What.Region]; var u = Projection.Unit(MapGeo.Rad(r.Lat), Meridian(r)); blaze.X = u.X; blaze.Y = u.Y; blaze.Z = u.Z; to = MapGeo.Smooth(.8f, 2.0f, actTime) * MapGeo.Smooth(act.Length, act.Length - .35f, actTime) * (r.Satellite ? 0 : 1); to *= .85f + .15f * MathF.Sin(actTime * 47) * MathF.Sin(actTime * 31);
            foreach (var d in drops) if (d.At <= actTime && d.At > actTime - dt) shake = Math.Min(1, shake + .07f * d.Size);
        }
        blaze.W = MapGeo.Damp(blaze.W, to, 14, dt);
    }
    /// <summary>How far the impacts throw the picture out of place, in pixels.</summary>
    Vector2 Shaken => shake <= 0 ? default : new Vector2(MathF.Sin(actTime * 83), MathF.Sin(actTime * 97 + 1)) * (shake * shake * 5);

    /// <summary>The large emblem over an uprising or a claim. It hangs this far above the mark of the province.</summary>
    const float Over = 82;
    void DrawCrest(Layer l)
    {
        if (act is { What.Kind: HappeningKind.Fleet, Film: false } && arrived && !Flying && built == act.World && FleetsOver(act.World!.Value).IndexOf(act.What.Attacker) is >= 0 and var n) { var (dock, k) = Haven(n, havens.Count); Sign(l, act.What.Attacker, dock + new Vector2(0, 40) * k, 11 * k, MapGeo.Smooth(1.0f, 1.3f, actTime)); return; }
        if (act is { What.Kind: >= HappeningKind.Triumph, Film: false } && arrived && !Flying) { SignDeed(l, act.What); return; }
        if (act == null || !arrived || Flying || act.What.Kind is not (HappeningKind.Uprising or HappeningKind.Claimed or HappeningKind.Base) || act.What.Mood == Uprising.Raid || !Target(act.What.Region, out var at, out _, out _, out _)) return;
        if (act.What.Detail == "rise city") { Raised(l, at); return; } var h = act.What; bool crown = h.Kind == HappeningKind.Claimed, idle = h.Mood == Uprising.Strike; float t = actTime, into = MapGeo.Smooth(0, .20f, t), gone = MapGeo.Smooth(act.Length, act.Length - .25f, t), fall = h.Success ? 0 : MapGeo.Smooth(.45f, act.Length, t); float r = (idle ? 36 : 52) * (1 + .8f * (1 - into)) * (1 + (crown || idle ? 0 : .07f * MathF.Max(0, MathF.Sin(t * 12))));
        if (h.Kind == HappeningKind.Base) { if (h.Detail.StartsWith("terms")) gone = MapGeo.Smooth(.92f, .62f, t / act.Length); else fall = MapGeo.Smooth(1.0f, 1.6f, t); } var c = idle ? Danger : Colors.White; if (fall > 0) c = c.Lerp(Ui.Mute, Math.Min(1, fall * 1.6f));
        // Whoever claims the seat puts the wings of the Society beside their own emblem.
        if (crown) for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 3; i++) { float y = -Over + 34 * fall - 24 + i * 12, wide = (76 - i * 18) * into; Vector2 a = at + new Vector2(side * (62 - i * 6), y), b = a + new Vector2(side * wide, 0); l.Bar(a - new Vector2(side * 1.5f, 0), b + new Vector2(side * 1.5f, 0), 7, Night.Alpha(.7f * into * gone)); l.Bar(a, b, 3.6f, White.Alpha(into * gone * (1 - .6f * fall))); }
        l.DrawSetTransform(at + new Vector2(0, -Over + 34 * fall), fall * (crown ? .9f : .5f), Vector2.One); l.DrawTextureRect(crown && h.Attacker >= 0 ? Ui.Crest(IdOf(h.Attacker)) : idle ? Ui.Icon("strike") : Ui.Crest("rising"), new Rect2(-r, -r, 2 * r, 2 * r), false, c.Alpha(into * gone * (1 - .5f * fall))); l.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
