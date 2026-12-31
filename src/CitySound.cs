using Godot;
using RedRising.Rules;
using Color = Godot.Color;
using Signal = RedRising.Rules.Signal;

namespace RedRising;

/// <summary>
/// What a city sounds like. A few long loops lie over each other, and what the camera sees decides how loud each of them is: the whole town from high above, the quarter below, the water, the weather, how the people feel, and whatever this place has that no other has.
/// Single sounds, such as a shuttle or thunder, come between them by chance. CityStage tells it when somebody arrives, moves on and leaves. All of it runs on the main thread.
/// </summary>
public sealed class CitySound
{
    /// <summary>More than this at the same time is only noise, so the quietest ones go.</summary>
    const int Most = 8; const float Often = .15f;
    readonly Dictionary<string, Voice> beds = []; readonly Dictionary<string, float> want = []; readonly List<Voice> single = []; readonly Dictionary<string, float> due = [];
    Voice? cloud, word; float wait, look, wet, arrived; int region = -1, flashes, room; Zone? quarter; Block? mine, yard; bool covered, stolen, warned, leaving; CityState.Facts? told; Random dice = new(1);

    // ------------------------------------------------------------ coming and going

    /// <summary>The camera has dived into the clouds, and the city is not there yet.</summary>
    public void Clouds(int at) { Stop(.15f); leaving = false; region = at; dice = new(at * 31 + 7); cloud = Sfx.Loop(at == Lore.Lykos ? "city_shaft" : CloudCover.Look(at).Kind == 2 ? "city_hull" : "city_cloud", -1, .12f); if (covered) cloud?.Fade(0, .05f); }
    /// <summary>The clouds part.</summary>
    public void Begin() { leaving = false; cloud?.Stop(1.4f); cloud = null; if (!covered) { Add(Sfx.Play("city_reveal")); Add(Sfx.Play("city_name", wait: 1.9f)); } (wait, look, arrived, flashes, room, stolen, warned, told, quarter) = (0, 0, 0, -1, 0, true, true, null, null); due.Clear(); }
    public void Leave() { if (leaving) return; leaving = true; Sfx.Play("city_leave"); Fade(.55f); word?.Stop(.2f); word = null; }
    /// <summary>Everything ends at once. Nothing is heard of a city that nobody is in.</summary>
    public void Stop(float seconds) { if (region < 0) return; Fade(seconds); cloud?.Stop(seconds); word?.Stop(seconds); cloud = word = null; region = -1; }
    void Add(Voice? v) { if (v != null) single.Add(v); }
    void Fade(float seconds) { foreach (var v in beds.Values) v.Stop(seconds); beds.Clear(); foreach (var v in single) v.Stop(seconds); single.Clear(); }
    /// <summary>Something covers the whole screen, such as the HC. The city goes on behind it, and is not heard.</summary>
    public void Cover(bool on) { covered = on; flashes = -1; cloud?.Fade(on ? 0 : 1, .3f); foreach (var v in beds.Values) v.Fade(0, .3f); if (on) { foreach (var v in single) v.Stop(.3f); single.Clear(); word?.Stop(.2f); word = null; } wait = 0; }
    /// <summary>To another place of the city. Another room lies behind mist, and the way there is a lift or a tunnel.</summary>
    public void Go(bool mist, float far) { if (covered) return; if (mist) Sfx.Play("city_mist"); else Sfx.Play("city_glide", Mathf.Lerp(-8, 0, Math.Clamp(far / 900, 0, 1)), gap: .3f); }

    // ------------------------------------------------------------ the mix

    /// <summary>Which sound belongs to this place alone, how loud it is from high above, and how loud from close by.</summary>
    static (string Name, float High, float Near)[] Own(int region, int room, int stop) => region switch
    {
        Lore.Lykos => [(room switch { 0 => "place_lykos", 1 => "place_silk", 2 => "place_drill", _ => "place_taiga" }, 1, 1)], Lore.Phobos => [(room == 1 ? "place_cages" : "place_station", 1, .8f)], Lore.Ceres => [(room == 1 ? "place_tanks" : "place_airless", 1, 1)], Lore.HighCity => room == 1 ? [("place_undercity", 1, 1)] : stop == 1 ? [("place_towers", .7f, .5f), ("place_opera", .8f, 1)] : [("place_towers", 1, .8f)],
        Lore.Citadel => stop switch { 1 => [("place_senate", .7f, 1)], 3 => [("place_roof", 1, 1)], _ => [("city_park", .5f, .9f)] }, Lore.Agea => stop switch { 2 => [("place_yards", .8f, .9f)], 3 => [("air_wind", .8f, .8f), ("place_canyon", .5f, .3f)], _ => [("place_canyon", 1, .5f)] },
        Lore.Flaminius => [("place_station", 1, .9f)], Lore.VenusYards or Lore.Dockyards => [("place_yards", 1, .9f), ("place_station", .6f, .5f)], Lore.Hildas => [("place_radio", .9f, .9f), ("place_station", .7f, .7f)], Lore.Hellas => [("place_furnaces", .8f, .9f)], Lore.Tharsis or Lore.Syrtis or Lore.Discovery => [("place_pit", .8f, .8f)],
        Lore.Acidalia => [("place_slips", .7f, .9f)], Lore.Utopia or Lore.Lada => [("place_pumps", .8f, .9f)], Lore.Argyre or Lore.Callisto => [("place_camp", .8f, .8f)], Lore.FarSide => [("place_torches", .9f, .9f)], Lore.SouthernIce => stop == 3 ? [("place_roof", 1, 1)] : [("place_tribe", .9f, 1)], Lore.Attica => [("place_peaks", 1, .6f)],
        Lore.Africa or Lore.Arcadia => [("place_grass", .7f, 1)], Lore.Americas => [("place_wheat", .8f, 1)], Lore.Ishtar => [("place_cascades", .8f, 1)], Lore.Aphrodite => [("place_atoll", .7f, 1)], Lore.Caloris => [("place_dome", 1, .8f)], Lore.Borealis => [("place_mirrors", .9f, 1)], Lore.Serenity => [("place_towers", .9f, .6f)],
        Lore.Ganymede => [("place_forest", .8f, 1)], Lore.Io => [("place_volcano", 1, .7f)], Lore.Titan => [("place_haze", 1, .9f)], Lore.Iapetus => [("place_airless", 1, 1)], Lore.Enceladus => [("place_geyser", 1, .6f)], _ => [],
    };
    static string Water(int region) => region switch { Lore.Europa => "water_giant", Lore.SouthernIce or Lore.Enceladus => "water_ice", Lore.Aphrodite => "water_lagoon", Lore.Agea or Lore.Asia or Lore.Europe => "water_river", Lore.Serenity or Lore.Anguis or Lore.Titan or Lore.Hellas or Lore.Argyre or Lore.Chryse => "water_dock", _ => "water_sea" };
    static string Quarter(Zone z) => z switch { Zone.High => "city_rich", Zone.Low => "city_poor", Zone.Palace => "city_palace", Zone.Plaza => "city_plaza", Zone.Market => "city_market", Zone.Port => "city_port", Zone.Barracks => "city_barracks", Zone.Works => "city_works", Zone.Park or Zone.Fields => "city_park", _ => "city_street" };
    void Want(string name, float level) { if (level > .02f) want[name] = Math.Max(want.GetValueOrDefault(name), Math.Min(level, 1)); }

    /// <param name="stop">The place in the list of the plan.</param>
    /// <param name="feast">A Triumph rides through the city this turn (1), or it waits for one (.5).</param>
    public void Step(float dt, CityScene city, CityCamera cam, int stop, float feast, bool calm)
    {
        arrived += dt; if (covered || leaving) return; single.RemoveAll(v => !v.Alive); foreach (var k in due.Keys.ToList()) due[k] -= dt; if ((wait -= dt) > 0) return; wait = Often;
        var plan = city.Plan; var f = city.State.Now; var air = city.Weather.Now; var sky = cam.At.Look ?? plan.Look; bool below = city.Weather.Below, under = sky.Under && !below, airless = plan.Look.Sight > 30000 || plan.Look.Site == Site.Deck, hall = cam.At.Hall && cam.Away < 170, town = !hall && cam.At.Room == 0; float night = city.Sky.Night;
        if (room != cam.At.Room) { room = cam.At.Room; look = 0; } if ((look -= Often) <= 0) { look = .3f; Around(plan, cam); }
        // Close to the ground the quarter is heard, and from high above the town as a whole.
        float near = 1 - MapGeo.Smooth(45, 420, cam.Away), high = MapGeo.Smooth(70, 520, cam.Away), busy = city.Life.Crowds * Mathf.Lerp(1, .55f, night), cars = city.Life.Traffic * Mathf.Lerp(1, .6f, night), hush = 1 - .35f * Math.Max(air.Veil * .5f, air.Snow); want.Clear();
        foreach (var (name, far, close) in Own(plan.Region, cam.At.Room, stop)) Want(name, Mathf.Lerp(far, close, near) * (f.Rebels || f.Mood >= Obedience.Striking ? .55f : 1));
        if (town && !airless && !under) { Want("city_far", (.35f + .55f * high) * (.35f + .65f * busy) * hush); if (plan.Kind.Cars) Want("city_traffic", (.3f + .5f * near) * cars * hush); }
        if (town && quarter is { } q && q != Zone.Mine) Want(Quarter(q), near * busy * hush * (airless ? .6f : 1));
        if (wet > 0 && cam.At.Room == 0 && !hall) Want(Water(plan.Region), wet * (1 - .6f * MapGeo.Smooth(150, 900, cam.Away)));
        // Mines, building sites and the drill yard, each where it is.
        bool idle = f.Mood >= Obedience.Striking || f.Rebels; if (town && mine != null) Want(idle ? "city_mine_idle" : "city_mine", Reach(cam, mine.Mid, 60, 380) * (idle ? .8f : Math.Min(1, .5f + .2f * f.Mines)));
        if (town && f.Sites.Count > 0) Want("city_site", near * .7f); if (town && yard != null) { Want("city_barracks", Reach(cam, yard.Mid, 40, 260) * (f.Troops is 0 ? .2f : 1)); if (f.Forts >= 3) Want("city_yard", Reach(cam, yard.Mid, 25, 150)); }
        // How the people feel. In the city of a rival nobody knows, and nothing is heard of it.
        if (cam.At.Room == 0 || plan.Region == Lore.Lykos) { if (f.Rebels) Want("city_rebels", .55f + .45f * near); else if (f.Mood == Obedience.Defiant) Want("city_tense", 1); else if (f.Mood == Obedience.Striking) Want("city_strike", .5f + .5f * near); else if (feast > 0) Want("city_feast", feast * (.6f + .4f * near)); if (!f.Rebels && f.Anger > .3f) Want("city_march", (f.Anger - .2f) * near); }
        if (town && f.War != null) Want("city_ruins", .8f); if (town && (f.Rebels || f.War != null || f.Anger >= .55f)) Want("city_fire", near * .7f);
        // The sky.
        if (below) Want("air_drops", .9f); else if (!under && !airless && plan.Region != Lore.Caloris) Sky(city.Weather.Called, air, hall ? .15f : 1, near);
        if (!hall && !under && !below && !airless && air.Rain < .2f && air.Snow < .2f && air.Grit < .2f) { if (sky.Lush > .5f) { Want("city_birds", (1 - night) * (.35f + .5f * near) * sky.Lush); Want("city_night", night * (.3f + .6f * near)); } else if (town) Want("city_lamps", night * (.2f + .7f * near)); }
        Set(calm ? 1 : .6f); Chance(city, cam, near, town, airless, under || hall);
        // Lightning is seen first.
        if (flashes < 0) flashes = city.Weather.Flashes; else if (flashes != city.Weather.Flashes) { flashes = city.Weather.Flashes; float late = .5f + 2.5f * (float)dice.NextDouble(), turn = MapGeo.Rad(city.Weather.From - cam.Az); if (Sfx.Play("air_thunder#" + (late < 1.2f ? 1 + dice.Next(2) : 3 + dice.Next(3)), (hall ? -14 : 0) - late * 1.5f, side: MathF.Sin(turn) * .6f, wait: late) is { } t) single.Add(t); }
        Told(f, plan); Screens(city.Screens, cam, f);
    }
    void Sky(Weather? called, Air a, float share, float near)
    {
        Want("air_storm", a.Storm * share); Want("air_rain", a.Rain * (1 - a.Storm) * share); Want("air_snow", a.Snow * share); Want(called switch { Weather.Ash => "air_ash", Weather.Sulfur => "air_sulfur", _ => "air_dust" }, a.Grit * share);
        float dry = 1 - Math.Max(Math.Max(a.Storm, a.Rain), Math.Max(a.Snow, a.Grit)); Want(a.Wind > 1.8f ? "air_wind" : "air_breeze", dry * share * (.7f - .25f * near) * Math.Min(1, a.Wind));
    }
    /// <summary>How loud something is that stands there: all of it up to near, and nothing beyond far.</summary>
    static float Reach(CityCamera cam, Vector2 at, float near, float far) { var p = cam.GlobalPosition; return 1 - MapGeo.Smooth(near, far, new Vector2(p.X - at.X, p.Z - at.Y).Length() * .6f + new Vector2(cam.On.X - at.X, cam.On.Y - at.Y).Length() * .4f); }
    /// <summary>The quarter where the camera looks, the nearest mine and drill yard, and how much water there is around.</summary>
    void Around(CityPlan plan, CityCamera cam)
    {
        var on = cam.On; float best = 260, dig = 500, drill = 400; quarter = null; mine = yard = null;
        foreach (var b in plan.Blocks) { float d = b.Mid.DistanceTo(on), edge = d - Math.Min(b.Wide, b.Deep) / 2; if (edge < best) (best, quarter) = (edge, b.Zone); if (b.Zone == Zone.Mine && d < dig) (dig, mine) = (d, b); if (b.Zone == Zone.Barracks && d < drill) (drill, yard) = (d, b); }
        if (plan.Water < -1e4f || plan.Look.Fluid is Fluid.None or Fluid.Lava) { wet = 0; return; } float reach = Math.Clamp(cam.Away * .5f, 60, 420), sum = plan.Y(on) < plan.Water ? 2 : 0; for (int i = 0; i < 12; i++) { var p = on + Vector2.FromAngle(i * MathF.Tau / 12) * reach * (i % 2 == 0 ? 1 : .45f); if (plan.Y(p) < plan.Water) sum++; } wet = Math.Clamp(sum / 7, 0, 1);
    }
    /// <summary>Brings the loops to what is wanted now.</summary>
    void Set(float share)
    {
        share *= MapGeo.Smooth(0, 1.6f, arrived); var chosen = want.OrderByDescending(w => w.Value).Take(Most).ToDictionary(w => w.Key, w => w.Value); foreach (var name in beds.Keys.Where(k => !chosen.ContainsKey(k)).ToList()) { beds[name].Stop(1.1f); beds.Remove(name); }
        foreach (var (name, level) in chosen) { if (!beds.TryGetValue(name, out var v) || !v.Alive) { if (Sfx.Loop(name, 0, 1.2f) is not { } fresh) continue; beds[name] = v = fresh; } if (Math.Abs(v.Want - level * share) > .015f) v.Fade(level * share, .6f); }
    }

    // ------------------------------------------------------------ what comes by chance

    /// <summary>Says whether it is time for this one again, and sets the next time.</summary>
    bool Time(string what, float least, float most) { if (!due.TryGetValue(what, out float t)) { due[what] = least * (.3f + (float)dice.NextDouble()); return false; } if (t > 0) return false; due[what] = least + (most - least) * (float)dice.NextDouble(); return true; }
    void Pass(string name, float db, float pitch = 1) { if (Sfx.Play(name, db, pitch, ((float)dice.NextDouble() - .5f) * 1.2f) is { } v) single.Add(v); }
    void Chance(CityScene city, CityCamera cam, float near, bool town, bool airless, bool inside)
    {
        var plan = city.Plan; if (inside) return; bool open = !airless;
        if (plan.Pads.Count > 0 && town && city.Life.Traffic > .2f && Time("shuttle", 22, 55)) Pass("place_shuttle", -10 + 10 * near); if (plan.Kind.Trams && town && cam.Away < 260 && city.Life.Traffic > .2f && Time("tram", 12, 28)) Pass("place_tram", -8 + 8 * near);
        switch (plan.Region)
        {
            case Lore.Anguis: if (Time("bell", 24, 60)) Pass("place_bell", -4); break; case Lore.Europe: if (Time("bell", 40, 90)) Pass("place_bell#1", -5, .72f); break; case Lore.Europa: if (Time("breaker", 6, 15)) Pass("place_breaker", -2); break;
            case Lore.SouthernIce when open: if (Time("griffin", 14, 40)) Pass("place_griffin", -4); if (Time("faces", 35, 80)) Pass("place_faces", -2); break;
        }
    }
    /// <summary>The freighter of Africa begins to climb.</summary>
    public void Launch() { if (!covered && region >= 0 && Sfx.Play("place_launch", side: .1f) is { } v) single.Add(v); }
    /// <summary>What the player has ordered can be seen in the city at once.</summary>
    void Told(CityState.Facts f, CityPlan plan)
    {
        if (told == null) { told = f; return; } if (ReferenceEquals(told, f)) return; int sites = f.Sites.Count - told.Sites.Count, troops = f.Recruits - told.Recruits; bool same = told.Owner == f.Owner && told.War == f.War; told = f; if (!same) return;
        if (sites > 0) Sfx.Play("site_begins", wait: .15f); else if (troops > 0) Sfx.Play("site_troops", wait: .15f); else if (sites < 0 || troops < 0) Sfx.Play("site_ends", wait: .15f);
    }
    /// <summary>The Rising breaks into the great screens, or they warn the people.</summary>
    void Screens(CityScreens on, CityCamera cam, CityState.Facts f)
    {
        float level = -16 * MapGeo.Smooth(40, 420, cam.Away); bool now = on.Broken, warns = on.Warns; if (cam.Away < 420 && f.Signal != Signal.Black) { if (now && !stolen) Pass("screen_break", level); if (warns && !warned && cam.Away < 250) Pass("screen_alarm", level); } (stolen, warned) = (now, warns);
    }

    // ------------------------------------------------------------ the people

    /// <summary>Somebody in the street says a line. Nobody hears the words, only the voice of the Color.</summary>
    public void Speak(string voice, string figure, int who, float late)
    {
        if (covered) return; word?.Stop(.08f); string name = voice == "Child" ? "say_child" : $"say_{voice.ToLowerInvariant()}_{(figure.EndsWith("_f") || figure.Contains("woman") || figure.Contains("wife") ? "f" : figure.EndsWith("_m") || figure.Contains("man") || figure.Contains("guard") || figure.Contains("giant") ? "m" : who % 2 == 0 ? "m" : "f")}"; word = Sfx.Play(name, wait: late, gap: .3f, pitch: .94f + .12f * ((uint)who * 7 % 11 / 10f));
    }
    public void Hush() { if (word is { Alive: true } w) w.Stop(.15f); word = null; }
}
