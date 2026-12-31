using Godot;

namespace RedRising;

/// <summary>
/// A sound that belongs to a moment of something that runs by a clock, such as a film or the picture of a happening on the map.
/// A loop is heard until Until, or until the whole thing ends. Two names are no sounds: "*" makes all loops that run now louder or quieter, to Level, and "music:MOOD" changes the music.
/// </summary>
public readonly record struct Cue(float At, string Name, float Db = 0, float Side = 0, float Pitch = 1, float Until = 0, float Rise = .25f, float Fall = .35f, float Level = 1)
{
    /// <summary>The same sound at each of these times, but never two of them closer together than gap: where a hundred guns fire, the ear only wants some of them. Sway throws them to the left and to the right by turns.</summary>
    public static IEnumerable<Cue> Many(string name, float gap, float db, float sway, params float[] times)
    {
        float last = -9; int k = 0; foreach (float t in times) { if (t - last < gap) continue; last = t; k++; yield return new(t, name, db - k % 3, (k % 2 == 0 ? 1 : -1) * sway * (.5f + .5f * (k * 7 % 5) / 4f)); }
    }
}

/// <summary>Lets the cues of one film or happening be heard while its clock runs. Whoever holds it stops it.</summary>
public sealed class Track(IReadOnlyList<Cue> cues, float length)
{
    readonly List<(Cue Cue, Voice Voice)> held = []; readonly List<Voice> rung = []; float was = -1;
    /// <summary>The clock now stands at this time. Everything since the last call begins. What lies more than a moment back is left out, because a picture that was jumped over makes no sound.</summary>
    public void Go(float at)
    {
        foreach (var c in cues) if (c.At > was && c.At <= at) Begin(c, at);
        for (int i = held.Count - 1; i >= 0; i--) if (at >= End(held[i].Cue)) { held[i].Voice.Stop(held[i].Cue.Fall); held.RemoveAt(i); }
        was = at;
    }
    float End(Cue c) => c.Until > 0 ? c.Until : length - c.Fall;
    void Begin(Cue c, float at)
    {
        if (c.Name.StartsWith("music:")) { Music.Over(this, c.Name[6..], c.Rise); return; }
        if (c.Name == "*") { foreach (var (_, v) in held) v.Fade(c.Level, c.Rise); return; }
        bool loop = SoundList.All.TryGetValue(c.Name, out var s) && s.Loop; if (loop ? at >= End(c) : at - c.At > .25f) return;
        if (loop) { if (Sfx.Loop(c.Name, c.Db, c.Rise, c.Pitch) is { } v) held.Add((c, v)); }
        else if (Sfx.Play(c.Name, c.Db, c.Pitch, c.Side, gap: 0) is { } v) { if (c.Until > 0) held.Add((c, v)); else rung.Add(v); }
    }
    /// <summary>Ends all of it. The tails of what has already been heard may ring on over a cut in the picture, unless the player has jumped over it.</summary>
    public void Stop(float seconds, bool tails = false) { foreach (var (_, v) in held) v.Stop(seconds); held.Clear(); if (!tails) foreach (var v in rung) v.Stop(seconds); rung.Clear(); Music.Back(this, 1.2f); was = float.MaxValue; }
}

/// <summary>A loop that is heard for as long as this stands in the tree, for a dialog or a panel with an air of its own.</summary>
public partial class Hum : Node
{
    readonly string name = ""; readonly float db, rise, fall; Voice? voice;
    public Hum() { }
    public Hum(string name, float db = 0, float rise = .8f, float fall = .6f) => (this.name, this.db, this.rise, this.fall) = (name, db, rise, fall);
    public override void _EnterTree() => voice = Sfx.Loop(name, db, rise);
    public override void _ExitTree() { voice?.Stop(fall); voice = null; }
}
