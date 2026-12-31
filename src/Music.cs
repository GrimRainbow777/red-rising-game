using Godot;

namespace RedRising;

/// <summary>
/// Which music is heard. The match says what the mood is, and Music finds a piece that fits it, lets it end, leaves some air and takes another one.
/// Whatever comes over the match for a while, such as the HC, a film or a duel, lays its own mood on top. Below it the piece stands still, and goes on from there when it is gone.
/// </summary>
public static class Music
{
    /// <summary>The pieces for each mood, and how many seconds of silence may lie between two of them. A piece that has no file yet is passed over.</summary>
    static readonly Dictionary<string, (string[] Pieces, float Least, float Most)> moods = new()
    {
        ["title"] = (["song_title"], 6, 10),
        ["court"] = (["song_court_1", "song_court_2", "song_court_3"], 14, 34),
        ["war"] = (["song_war_1", "song_war_2"], 10, 26),
        ["rising"] = (["song_rising_1", "song_rising_2"], 12, 30),
        ["claim"] = (["song_claim"], 8, 16),
        ["space"] = (["song_space"], 14, 30),
        ["battle"] = (["song_battle"], 0, 0), ["rain"] = (["song_rain"], 0, 0), ["duel"] = (["song_duel"], 0, 0), ["triumph"] = (["song_triumph"], 0, 0), ["rite"] = (["song_rite"], 0, 0),
        ["victory"] = (["song_victory"], 600, 600), ["defeat"] = (["song_defeat"], 600, 600), ["silence"] = ([], 600, 600),
        // A rival claims the seat, the last provinces of a House, and what is left when the Rising has won.
        ["threat"] = (["song_threat"], 6, 14), ["last"] = (["song_last"], 10, 22), ["ashes"] = (["song_ashes"], 600, 600),
        // Below the voices of the HC, one bed for each channel. They stay so far back that nobody would call them music.
        ["hc_society"] = (["bed_society"], 0, 0), ["hc_legions"] = (["bed_legions"], 0, 0), ["hc_circuit"] = (["bed_circuit"], 0, 0), ["hc_net"] = (["bed_net"], 0, 0), ["hc_black"] = (["bed_black"], 0, 0), ["hc_live"] = (["bed_live"], 0, 0), ["hc_live_taken"] = (["bed_live_taken"], 0, 0),
    };
    sealed class Layer { public object Who = ""; public string Mood = "silence", Piece = ""; public Voice? Now; public float Air, Rise = 2; public bool Below; }
    static readonly List<Layer> layers = []; static readonly List<Layer> leaving = []; static readonly Dictionary<object, float> hushed = []; static float duck = 1, shown = -1; static float brief;

    /// <summary>The mood of the game itself, below everything else. The same mood again changes nothing.</summary>
    /// <param name="over">Seconds in which one piece gives way to the other.</param>
    /// <param name="air">Seconds until the new piece begins, when something else has to be heard before it.</param>
    public static void Mood(string mood, float over = 3, float air = 0) { Put("match", mood, over, true); if (air > 0 && layers.Find(l => l.Who.Equals("match")) is { Now: null } l) l.Air = air; }
    /// <summary>One screen gives way to another: whatever lay over the music goes, and only the lowest layer stays.</summary>
    public static void Clear() { foreach (var l in layers.Where(l => !l.Who.Equals("match")).ToList()) { layers.Remove(l); l.Now?.Stop(1); } hushed.Clear(); }
    /// <summary>Lays a mood over the others until Back is called with the same who. One that already lies there comes to the top again and goes on where it was. "silence" lets nothing be heard.</summary>
    public static void Over(object who, string mood, float rise = 1.2f) => Put(who, mood, rise, false);
    public static void Back(object who, float seconds = 1.6f) { if (layers.Find(l => l.Who.Equals(who) && !l.Who.Equals("match")) is { } x) { layers.Remove(x); x.Now?.Stop(seconds); foreach (var l in layers) l.Rise = seconds; } }
    static void Put(object who, string mood, float over, bool floor)
    {
        if (!moods.ContainsKey(mood)) { GD.PushWarning($"There is no music for {mood}."); return; } var l = layers.Find(x => x.Who.Equals(who)); if (l != null && !floor && layers[^1] != l) { layers.Remove(l); layers.Add(l); l.Rise = over; } if (l?.Mood == mood) return;
        if (l == null) { l = new Layer { Who = who }; if (floor) layers.Insert(0, l); else layers.Add(l); } l.Now?.Stop(over); (l.Now, l.Mood, l.Air, l.Rise) = (null, mood, l.Mood == "silence" ? 0 : over * .35f, over); foreach (var p in moods[mood].Pieces) if (Sfx.Known(p)) Sfx.Fetch(p);
    }
    /// <summary>What is on top now.</summary>
    public static string Current => layers.Count > 0 ? layers[^1].Mood : "silence";
    /// <summary>Makes the music quieter for as long as who wants it: 1 is as always, 0 silent.</summary>
    public static void Hush(object who, float to) { if (to >= 1) hushed.Remove(who); else hushed[who] = to; }
    /// <summary>Makes room for a moment, so that a fanfare or a blow stands alone.</summary>
    public static void Aside(float seconds) => brief = Math.Max(brief, seconds);

    internal static void Turn(float dt)
    {
        for (int i = 0; i < layers.Count; i++)
        {
            var l = layers[i]; bool top = i == layers.Count - 1;
            if (!top) { if (l.Now is { Alive: true } v) { if (!l.Below) v.Fade(0, Math.Max(.05f, layers[^1].Rise)); else if (v.Level <= 0 && !v.Hold) v.Hold = true; } l.Below = true; continue; }
            if (l.Below) { l.Below = false; if (l.Now is { Alive: true } v) { v.Hold = false; v.Fade(1, l.Rise); } }
            if (l.Now is { Done: true } or { Ends: true }) { l.Now = null; var (_, least, most) = moods[l.Mood]; l.Air = (float)GD.RandRange(least, most); l.Rise = .05f; }
            if (l.Now != null || (l.Air -= dt) > 0) continue; var all = moods[l.Mood].Pieces.Where(Sfx.Known).ToList(); if (all.Count == 0) { l.Air = 600; continue; }
            // Another piece than the last one, if there is another.
            if (all.Count > 1) all.Remove(l.Piece); l.Piece = all[(int)(GD.Randi() % (uint)all.Count)]; l.Now = Sfx.Loop(l.Piece, 0, Math.Max(.05f, l.Rise)); if (l.Now == null) l.Air = 2;
        }
        float want = hushed.Count > 0 ? hushed.Values.Min() : 1; if (brief > 0) { brief -= dt; want = Math.Min(want, .3f); } duck = Mathf.MoveToward(duck, want, dt * (want < duck ? 3 : .7f));
        float volume = Settings.Volume(Sfx.Songs) * duck; if (Math.Abs(volume - shown) > .0005f && AudioServer.GetBusIndex(Sfx.Songs) is > 0 and var bus) { shown = volume; AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Math.Max(1e-5f, volume * volume))); }
    }
}
