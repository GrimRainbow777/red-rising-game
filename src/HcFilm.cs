using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// The pictures of the HC. They are read in the background, so that nothing ever waits for them, and only those that somebody shows stay in memory.
/// Take returns null until a picture is there. A picture that does not exist stays null forever, and then the pyramid turns.
/// </summary>
public static class Footage
{
    static readonly Dictionary<string, Texture2D> held = []; static readonly HashSet<string> asked = [], missing = [], again = []; static int users, left;
    static string Path(string key) => $"res://assets/footage/{key}.webp";
    static readonly Dictionary<string, bool> there = []; public static bool Has(string key) => there.TryGetValue(key, out bool b) ? b : there[key] = ResourceLoader.Exists(Path(key));
#if DEBUG
    /// <summary>Pictures from any folder, before they are part of the game.</summary>
    public static void Put4Test(string key, Texture2D t) { held[key] = t; there[key] = true; }
#endif
    /// <summary>What else can be filmed when every picture of a subject already runs in the same program. The first ones fit best.</summary>
    static string[] Kin(string subject) => subject switch
    {
        "battle" => ["raid", "legions"], "rain" => ["battle"], "raid" or "massacre" => ["uprising", "battle"], "uprising" => ["strike", "raid"], "strike" => ["mine", "uprising"], "legions" => ["place_39", "place_7", "battle", "triumph"], "fleet" => ["docks", "boarding"], "ships" => ["docks_2", "place_35"], "boarding" or "mutiny" => ["fleet", "docks"], "pirate" => ["refuge", "place_22", "uprising"], "docks_1" => ["market", "relief"], "place_22" => ["place_18", "market_1"], "place_33" => ["docks_2", "place_34"], "docks" => ["fleet", "place_35"],
        "senate" => ["place_15", "address", "throne", "reform"], "senate_1" => ["senate_2", "place_15"], "address" => ["senate", "throne"], "reform" or "ceremony" => ["senate", "place_15"], "throne" or "kneel" or "praetorians" => ["oath", "senate", "place_15"], "oath" => ["kneel", "throne"], "treaty" or "guest" => ["bribe", "gala", "senate"], "bribe" => ["treaty", "market"], "triumph" => ["legions", "ceremony"],
        "duel" => ["circuit", "gala"], "circuit" => ["duel", "gala"], "gala" => ["place_16", "drama"], "drama" => ["gala", "place_16"], "market" => ["advert", "relief", "docks"], "mine" => ["strike", "place_32", "place_2"], "base" or "refuge" => ["mine", "raid"], "gallows" => ["strike", "massacre"], "relief" => ["market", "plague"], "plague" => ["relief", "terraform"], "contact" => ["ice", "place_14"], "ice" => ["place_14", "weather"], "weather" => ["ice", "advert"], "ash" => ["uprising_2", "relief"], "advert" => ["place_27", "gala"], "terraform" => ["relief", "mine"], _ => [],
    };
    /// <summary>On a moon of towers or a dock nobody storms a wall under an open sky. There a battle goes from deck to deck. And the storm over the sea castle is weather for Europa only, every other place shows itself.</summary>
    static string Aloft(Story s) => s.Footage == "weather" && s.Region >= 0 && s.Region != Lore.Europa ? "place" : s.Region < 0 || !Lore.Regions[s.Region].Satellite && Lore.Regions[s.Region].World != World.Belt ? s.Footage : s.Footage switch { "battle" => "boarding", "uprising" => "mutiny", _ => s.Footage };
    /// <summary>All takes of one subject, and which of them comes first depends on the turn.</summary>
    static IEnumerable<string> Takes(string subject, int seed) { if (!Has(subject + "_1")) return Has(subject) ? [subject] : []; int n = 1; while (Has($"{subject}_{n + 1}")) n++; return Enumerable.Range(0, n).Select(i => $"{subject}_{(seed + i) % n + 1}"); }
    /// <summary>Every picture that fits a story, the best one first: its own subject, then the place itself, then something near to it.</summary>
    static IEnumerable<string> Choices(Story s)
    {
        int seed = s.Turn + s.Key.Sum(c => c) + Math.Max(0, s.Region); string subject = Aloft(s), place = s.Region >= 0 ? $"place_{s.Region}" : ""; if (subject == "place") subject = place == "" ? "senate" : place;
        foreach (var k in Takes(subject, seed)) yield return k; if (place != "" && Has(place)) yield return place; foreach (var kin in Kin(s.Footage == "place" ? s.Channel switch { Channel.Legions => "legions", Channel.Net => "refuge", _ => "senate" } : subject)) foreach (var k in Takes(kin, seed)) yield return k;
        // While a place has no picture of its own, its world lends one.
        if (s.Region >= 0) foreach (int r in Enumerable.Range(0, Lore.Regions.Length).Where(r => Lore.Regions[r].World == Lore.Regions[s.Region].World && Has($"place_{r}")).OrderBy(r => (r + s.Region + s.Turn) % 7)) yield return $"place_{r}";
    }
    static readonly Dictionary<(int, string, int, string), string> given = []; static (int, string, int, string) Sign(Story s) => (s.Turn, s.Key, s.Region, s.Headline);
    /// <summary>Gives every story of a program a picture of its own, the heaviest one first, so that nobody sees the same picture twice on one evening. A story keeps the picture it has, wherever it is told again. Black screens are all black.</summary>
    public static void Cast(IEnumerable<Story> program) { if (given.Count > 2000) given.Clear(); var taken = new HashSet<string>(); foreach (var s in program) { if (s.Footage == "black") { given[Sign(s)] = s.Footage; continue; } string? had = given.GetValueOrDefault(Sign(s)), first = null, free = had != null && !taken.Contains(had) ? had : null; if (free == null) foreach (var k in Choices(s)) { first ??= k; if (!taken.Contains(k)) { free = k; break; } } taken.Add(given[Sign(s)] = free ?? first ?? s.Footage); } }
    /// <summary>The key of the file for a story: the one its program has given it, or the first choice.</summary>
    public static string Of(Story s) => given.TryGetValue(Sign(s), out var k) ? k : Choices(s).FirstOrDefault() ?? s.Footage;
    public static Texture2D? Take(string key)
    {
        if (held.TryGetValue(key, out var t)) return t; if (missing.Contains(key)) return null; string path = Path(key);
        if (!asked.Contains(key)) { if (key == "" || !ResourceLoader.Exists(path) || ResourceLoader.LoadThreadedRequest(path) != Error.Ok) { missing.Add(key); return null; } asked.Add(key); return null; }
        switch (ResourceLoader.LoadThreadedGetStatus(path)) { case ResourceLoader.ThreadLoadStatus.InProgress: return null; case ResourceLoader.ThreadLoadStatus.Loaded: asked.Remove(key); if (ResourceLoader.LoadThreadedGet(path) is Texture2D got) { again.Remove(key); return held[key] = got; } if (again.Add(key)) return null; break; }   // now and then the engine is just putting the same picture away: then it is asked for once more
        asked.Remove(key); missing.Add(key); return null;
    }
    /// <summary>The small copy for lists, or the large one while there is none.</summary>
    public static string Small(string key) => Has("small/" + key) ? "small/" + key : key;
    /// <summary>How near everything in a picture is, white is close by. It gives a still picture its depth.</summary>
    public static string Near(string key) => "near/" + key;
    /// <summary>True when there is nothing to wait for.</summary>
    public static bool Settled(string key) => held.ContainsKey(key) || missing.Contains(key);
    /// <summary>Whoever shows pictures says so, and lets go when it closes. The last one takes all pictures out of memory, unless somebody new comes within a second: a window that is built again or opened again at once needs them all again.</summary>
    public static void Hold() => users++;
    public static void Release() { if (--users > 0) return; if (Godot.Engine.GetMainLoop() is not SceneTree tree) { held.Clear(); return; } int mine = ++left; tree.CreateTimer(1, true, false, true).Timeout += () => { if (users == 0 && mine == left) { held.Clear(); missing.Clear(); again.Clear(); } }; }
    /// <summary>A long evening before the HC does not collect every picture there is.</summary>
    public static void Trim(ICollection<string> keep) { if (held.Count > 26) foreach (var k in held.Keys.Where(k => !keep.Contains(k)).ToList()) held.Remove(k); }
}

/// <summary>How the camera moves inside a picture: from one middle and zoom to another and slowly back, how far near things slide, how much the hand shakes, and what drifts through the air.</summary>
public readonly record struct Move(Vector2 From, float Near, Vector2 To, float Far, float Slide = .008f, float Shake = 0, float Roll = 0, int Air = 0, float Seconds = 15)
{
    /// <summary>A battle shakes, a parade glides, the Senate is approached with respect.</summary>
    public static Move Of(string footage, Channel c, int seed)
    {
        float way = seed % 2 == 0 ? 1 : -1; Vector2 P(float x, float y) => new(.5f + x * way, .5f + y);
        var m = footage.Split('_')[0] switch
        {
            "battle" => new Move(P(-.035f, .02f), 1.18f, P(.04f, 0), 1.26f, .014f, 1, .006f, 1, 11), "rain" => new(P(-.02f, -.055f), 1.20f, P(.02f, .04f), 1.15f, .010f, .45f, .003f, 2, 13),
            "uprising" => new(P(.04f, .02f), 1.20f, P(-.04f, 0), 1.25f, .016f, .9f, .008f, 1, 10), "raid" or "boarding" or "mutiny" => new(P(-.03f, .02f), 1.18f, P(.04f, -.01f), 1.28f, .018f, .8f, .010f, 1, 9), "massacre" or "gallows" => new(P(0, -.01f), 1.24f, P(0, .01f), 1.10f, .006f, .12f, 0, 4, 18),
            "duel" or "circuit" => new(P(-.02f, .005f), 1.08f, P(.02f, 0), 1.13f, .018f, .12f, .010f, 6, 12), "triumph" or "praetorians" => new(P(-.065f, .01f), 1.16f, P(.065f, 0), 1.16f, .014f, 0, 0, 5, 18), "gala" or "drama" => new(P(.05f, 0), 1.14f, P(-.05f, 0), 1.17f, .012f, 0, 0, 6, 16),
            "senate" or "throne" or "address" or "kneel" or "oath" or "ceremony" or "reform" => new(P(0, .015f), 1.08f, P(0, -.012f), 1.20f, .006f, 0, 0, 4, 18), "fleet" or "ships" or "docks" or "pirate" => new(P(-.045f, .015f), 1.13f, P(.045f, -.015f), 1.17f, .014f, 0, .008f, 0, 19),
            "mine" or "base" or "refuge" => new(P(.01f, -.045f), 1.17f, P(-.01f, .035f), 1.14f, .013f, .06f, 0, 4, 16), "ice" => new(P(-.05f, 0), 1.15f, P(.05f, .01f), 1.15f, .012f, .08f, 0, 3, 17), "weather" => new(P(-.03f, 0), 1.12f, P(.03f, 0), 1.16f, .010f, 0, 0, 3, 18), "legions" => new(P(-.055f, .01f), 1.15f, P(.055f, .01f), 1.18f, .016f, .14f, 0, 4, 14),
            "strike" or "plague" or "relief" or "market" or "ash" => new(P(-.045f, .01f), 1.13f, P(.045f, .005f), 1.17f, .012f, .1f, 0, 4, 15), _ => new(P(-.035f, .015f), 1.09f, P(.035f, -.01f), 1.16f, .009f, 0, 0, 0, 17),
        };
        // The Society never lets a hand hold the camera. The legions always do.
        return c switch { Channel.Society => m with { Shake = m.Shake * .3f, From = new(.5f + (m.From.X - .5f) * .4f, m.From.Y), To = new(.5f + (m.To.X - .5f) * .4f, m.To.Y), Seconds = m.Seconds * 1.25f }, Channel.Legions => m with { Shake = Math.Max(m.Shake, .42f) }, Channel.Net => m with { Shake = Math.Max(m.Shake, .3f), Seconds = m.Seconds * .8f }, _ => m };
    }
    /// <summary>What the camera sees after so many seconds: the middle of the picture, zoom and roll, and how far near things have slid.</summary>
    public (Vector4 Shot, Vector2 Slide) At(float t, int seed)
    {
        float s = .5f - .5f * MathF.Cos(MathF.PI * (t + Seconds * .12f) / Seconds), zoom = Mathf.Lerp(Near, Far, s); var p = From.Lerp(To, s);
        float N(float speed, int k) => MathF.Sin(t * speed + seed * 1.7f + k * 2.1f) * .6f + MathF.Sin(t * speed * 2.37f + k * 4.4f + seed) * .4f;
        // A hand is never still, and now and then something hits the ground close by.
        float hit = Shake > .4f ? MathF.Exp(-(t * .37f + seed * .13f) % 1 * 9) * Shake : 0; p += new Vector2(N(2.1f, 0) * .0042f + N(23, 1) * .0052f * hit, N(1.7f, 2) * .0050f + N(27, 3) * .0090f * hit) * Math.Max(Shake, .06f); float roll = Roll * N(.9f, 4) + Shake * .0035f * N(1.3f, 5) + hit * .004f * N(19, 6);
        var slide = new Vector2((To.X - From.X >= 0 ? 1 : -1) * (s - .5f) * 2 * Slide + N(.7f, 7) * Slide * .25f, N(.6f, 8) * Slide * .2f); float half = .5f / zoom + .010f + MathF.Abs(roll) * .3f + Slide;
        return (new(Math.Clamp(p.X, half, Math.Max(half, 1 - half)), Math.Clamp(p.Y, half, Math.Max(half, 1 - half)), zoom, roll), slide);
    }
}

/// <summary>One living picture, with a cut to the next. While a picture is still on its way the pyramid shows.</summary>
public partial class HcFilm : ColorRect
{
    readonly ShaderMaterial look = MapArt.Material("hc_film"); readonly HcPyramid pyramid; string key = "", wanted = ""; Move move; int seed; float t, past; Texture2D? now; Channel taste;
    public HcFilm() { Color = Colors.Black; Material = look; MouseFilter = MouseFilterEnum.Ignore; pyramid = this.Add(new HcPyramid()).Fill(); look.SetShaderParameter("dim", 0f); }
    /// <summary>What a bought channel does to every picture.</summary>
    public float Soft { set => look.SetShaderParameter("soft", value); }
    /// <summary>True while the picture that was asked for has not arrived.</summary>
    public bool Waits => wanted != "" && wanted != key; public bool Empty => now == null; /// <summary>The picture that runs now, for whoever stands in its light.</summary>
    public Texture2D? Now => now; public string Line { set => pyramid.Text = value; }
    public void Show(string file, string footage, Channel channel, int seed)
    {
        wanted = file; next = (Move.Of(footage, channel, seed), seed, channel); if (file == key) Cut(now);
    }
    (Move, int, Channel) next;
    void Cut(Texture2D? t)
    {
        if (now != null && t != null) { look.SetShaderParameter("was", now); look.SetShaderParameter("shot_was", last); past = 1; } (move, seed, taste) = next; (now, key, this.t) = (t, wanted, 0); if (t != null) look.SetShaderParameter("now", t);
        look.SetShaderParameter("taste", (int)taste); look.SetShaderParameter("air", move.Air); look.SetShaderParameter("dim", t == null ? 0f : 1f); pyramid.Visible = t == null; pyramid.Clock = seed;
        var near = t == null ? null : Footage.Take(Footage.Near(key)); look.SetShaderParameter("has_deep", near == null ? 0f : 1f); if (near != null) look.SetShaderParameter("deep", near); deep = near != null;
    }
    /// <summary>How far whoever looks at it has moved their head. Near things answer to that.</summary>
    public Vector2 Lean { get; set; }
    Vector4 last = new(.5f, .5f, 1, 0); bool deep;
    /// <summary>Where a point of the picture is on the screen now, both from 0 to 1, for whoever draws on it.</summary>
    public Vector2 On(Vector2 point) => (point - new Vector2(last.X, last.Y)) * last.Z + new Vector2(.5f, .5f);
    /// <summary>Called by whoever shows it, once for every picture that is drawn.</summary>
    public void Step(float delta)
    {
        if (Waits) { var got = Footage.Take(wanted); if (got != null || Footage.Settled(wanted)) Cut(got); }
        if (!deep && now != null && Footage.Take(Footage.Near(key)) is { } near) { look.SetShaderParameter("deep", near); look.SetShaderParameter("has_deep", 1f); deep = true; }
        t += delta; past = Math.Max(0, past - delta / .45f); if (now == null) return; var (shot, slide) = move.At(t, seed); last = shot; look.SetShaderParameter("shot", shot); look.SetShaderParameter("slide", slide - Lean * new Vector2(.0075f, .0045f)); look.SetShaderParameter("clock", t + seed % 50); look.SetShaderParameter("past", past * past * (3 - 2 * past));
    }
}
