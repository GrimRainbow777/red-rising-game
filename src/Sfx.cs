using Godot;

namespace RedRising;

/// <summary>
/// Everything that can be heard. Sfx.Play lets a sound of tools/sound be heard once, Sfx.Loop until somebody stops it. Nothing here ever fails: a sound that is missing or not read yet is simply not heard.
/// What a sound is called stands in SoundList. How loud it is has been settled when it was made, so that a level here is only for what depends on the moment.
/// </summary>
public static class Sfx
{
    /// <summary>The volumes that the player can set. Everything is heard through Master.</summary>
    public const string Master = "Master", Songs = "Music", Effects = "Effects", World = "Ambience";
    /// <summary>Fanfares and the short motifs of the Houses. They follow the volume of the music, but they do not step aside for themselves when the music does.</summary>
    public const string Themes = "Themes";
    const string Folder = "res://assets/sound/"; static readonly Dictionary<string, AudioStream> ready = []; static readonly HashSet<string> asked = []; static readonly Dictionary<string, (ulong At, int Take)> last = [];
    public static bool Known(string name) => SoundList.All.ContainsKey(name);
    static string File(string name, int take) => SoundList.All[name] is var s && s.Takes > 1 ? $"{Folder}{s.Group}/{name}_{take + 1}.ogg" : $"{Folder}{s.Group}/{name}.ogg";
    public static string BusOf(string name) => SoundList.All[name].Group switch { "music" => Songs, "theme" => Themes, "city" => World, "map" when SoundList.All[name].Loop => World, _ => Effects };

    /// <summary>Makes the volumes and begins to read the short sounds in the background. Main calls it once, before anything else.</summary>
    public static void Begin(Node host)
    {
        if (AudioServer.GetBusIndex(Songs) < 0)
        {
            foreach (var bus in new[] { Songs, Themes, Effects, World }) { AudioServer.AddBus(); int i = AudioServer.BusCount - 1; AudioServer.SetBusName(i, bus); AudioServer.SetBusSend(i, Master); }
            AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -1, PreGainDb = 5, Release = .12f });   // many blasts at once never crack, and the volumes a new player starts with are as loud as in other games
        }
        if (Ears.Now == null) host.AddChild(new Ears()); Fetch("title_dawn");
        // One after another, those of the title page first, so that the map, the cities and the music never have to wait behind hundreds of files.
        var small = SoundList.All.Where(x => x.Value is { Loop: false, Group: not "music" }).OrderBy(x => x.Value.Group switch { "ui" => 0, "theme" => 1, "map" => 2, "hc" => 3, _ => 4 }).Select(x => x.Key).ToList();
        Behind.Run(() => { foreach (string name in small) for (int i = 0; i < SoundList.All[name].Takes && !Behind.Closing; i++) if (Mine(File(name, i))) Read(name, i); });
    }
    /// <summary>Reads a sound in the background, so that it is there when it is needed.</summary>
    public static void Fetch(string name)
    {
        if (!SoundList.All.TryGetValue(name, out var s)) { Missing(name); return; }
        for (int i = 0; i < s.Takes; i++)
        {
            int take = i; if (Mine(File(name, take))) Behind.Run(() => { if (!Behind.Closing) Read(name, take); });
        }
    }
    /// <summary>Whoever is the first to ask for a file reads it.</summary>
    static bool Mine(string path) { lock (ready) return asked.Add(path); }
    static void Read(string name, int take) { string path = File(name, take); if (!ResourceLoader.Exists(path) || GD.Load<AudioStream>(path) is not { } a) return; if (a is AudioStreamOggVorbis o) o.Loop = SoundList.All[name].Loop; lock (ready) ready[path] = a; }
    public static string Read4Test { get { lock (ready) return $"{ready.Count} of {asked.Count} files read"; } }
    /// <summary>Lets go of everything when the game ends, or the engine complains about what is left.</summary>
    public static void Drop() { Ears.Now?.Silence(); lock (ready) { ready.Clear(); asked.Clear(); } }
    /// <summary>The sound itself, or null while it is still being read.</summary>
    public static AudioStream? Get(string name, int take = 0) { if (!Known(name)) { Missing(name); return null; } Fetch(name); lock (ready) return ready.GetValueOrDefault(File(name, take)); }
    static readonly HashSet<string> missed = [];
    static void Missing(string name) { if (missed.Add(name)) GD.PushWarning($"There is no sound called {name}."); }

    /// <summary>Lets a sound be heard once. “name#2” asks for its second version, where the versions are different things.</summary>
    /// <param name="db">Louder or quieter than it was made.</param>
    /// <param name="pitch">1.1 is a little higher and faster.</param>
    /// <param name="side">-1 is the left edge of the screen and 1 the right one.</param>
    /// <param name="wait">Seconds until it begins.</param>
    /// <param name="gap">The same sound is not heard again before so many seconds have gone.</param>
    /// <returns>A handle for whoever may have to break it off.</returns>
    public static Voice? Play(string name, float db = 0, float pitch = 1, float side = 0, float wait = 0, float gap = .05f)
    {
        if (Ears.Now is not { } ears) return null; int only = -1; if (name.IndexOf('#') is > 0 and var mark) (only, name) = (name[mark + 1] - '1', name[..mark]); if (!Known(name)) { Missing(name); return null; } var s = SoundList.All[name]; ulong now = Time.GetTicksMsec() + (ulong)(wait * 1000);
        var (at, take) = last.GetValueOrDefault(name, (0ul, -1)); if (take >= 0 && Math.Abs((long)now - (long)at) < (long)(gap * 1000)) return null;
        // Never the same version twice in a row, and never quite the same pitch.
        if (only >= 0) take = Math.Min(only, s.Takes - 1); else if (s.Takes > 1) { int next = (int)(GD.Randi() % (uint)(take < 0 ? s.Takes : s.Takes - 1)); take = take >= 0 && next >= take ? next + 1 : next; pitch *= 1 + ((float)GD.Randf() - .5f) * .05f; db -= (float)GD.Randf() * 1.2f; } else take = 0;
        last[name] = (now, take); return ears.Start(name, take, db, pitch, side, wait, 0);
    }
    /// <summary>Lets a sound be heard until it is stopped. It rises for so many seconds.</summary>
    public static Voice? Loop(string name, float db = 0, float rise = .8f, float pitch = 1) => Ears.Now is not { } ears ? null : !Known(name) ? Gone(name) : ears.Start(name, 0, db, pitch, 0, 0, rise);
    static Voice? Gone(string name) { Missing(name); return null; }
    /// <summary>Where a point of the screen lies between left and right, for Play.</summary>
    public static float Side(float x) => Ears.Now is { } e ? Math.Clamp(x / Math.Max(1, e.GetViewport().GetVisibleRect().Size.X) * 2 - 1, -1, 1) * .8f : 0;
}

/// <summary>One sound that is being heard.</summary>
public sealed class Voice
{
    internal string Name = ""; internal int Take; internal AudioStreamPlayer? Flat; internal AudioStreamPlayer2D? Wide; internal float Db, Level = 1, Want = 1, Pace, Wait, Pitched = 1, Lost, Played; internal bool Ends, Done, Held;
    public bool Alive => !Done && !Ends;
    /// <summary>Lets it die away.</summary>
    public void Stop(float seconds = .5f) { if (Done) return; Ends = true; Want = 0; Pace = 1 / Math.Max(.01f, seconds); }
    /// <summary>Goes to another loudness: 1 is as it was made, 0 is silent.</summary>
    public void Fade(float to, float seconds = .5f) { if (Ends || Done) return; Want = Math.Max(0, to); Pace = Math.Max(.01f, Math.Abs(Want - Level)) / Math.Max(.01f, seconds); }
    public float Pitch { get => Pitched; set { Pitched = Math.Clamp(value, .05f, 8); if (Flat != null) Flat.PitchScale = Pitched; if (Wide != null) Wide.PitchScale = Pitched; } }
    /// <summary>Holds it where it is, or lets it go on, as when a film stands still.</summary>
    public bool Hold { get => Held; set { Held = value; if (Flat != null) Flat.StreamPaused = value; if (Wide != null) Wide.StreamPaused = value; } }
}

/// <summary>
/// The place where all sounds are played: a fixed number of players that are used again and again, one clock for everything that rises and falls, and the clicks of all buttons of the game.
/// The buttons do not know about it. Ears looks at what lies under the pointer, because giving each of the thousand buttons a sound of its own would make every panel slower.
/// </summary>
public partial class Ears : Node
{
    public static Ears? Now { get; private set; } readonly Stack<AudioStreamPlayer> flat = []; readonly Stack<AudioStreamPlayer2D> wide = []; readonly List<Voice> voices = []; const int Most = 48;
    Control? under; bool said; string? click; ulong quiet;
    public Ears() { Name = "Ears"; ProcessMode = ProcessModeEnum.Always; }
    public override void _EnterTree() => Now = this;
    public override void _ExitTree() { if (Now == this) Now = null; }
    /// <summary>For tests: what is being heard now.</summary>
    public IEnumerable<string> Heard => voices.Where(v => !v.Done && v.Wait <= 0 && (v.Flat ?? (Node?)v.Wide) != null).Select(v => $"{v.Name}{(v.Ends ? " (ending)" : "")} {v.Level:0.00}");
    /// <summary>For tests: every sound that has begun, in order.</summary>
    public static Action<string>? Listen4Test;

    internal Voice? Start(string name, int take, float db, float pitch, float side, float wait, float rise)
    {
        // When there is too much to hear, the oldest short sound makes room.
        if (voices.Count(v => !v.Done) >= Most) { if (voices.Find(v => !v.Done && SoundList.All[v.Name] is { Loop: false, Group: not "music" }) is { } old) Finish(old); else return null; }
        var x = new Voice { Name = name, Take = take, Db = db, Wait = wait, Pitched = pitch, Level = rise > 0 ? 0 : 1, Pace = rise > 0 ? 1 / rise : 0 }; string bus = Sfx.BusOf(name);
        if (Math.Abs(side) > .04f) { var p = wide.Count > 0 ? wide.Pop() : New(); var size = GetViewport().GetVisibleRect().Size; p.Position = new(size.X * (side + 1) / 2, size.Y / 2); p.Bus = bus; p.PitchScale = pitch; x.Wide = p; }
        else { var p = flat.Count > 0 ? flat.Pop() : this.Add(new AudioStreamPlayer()); p.Bus = bus; p.PitchScale = pitch; x.Flat = p; }
        voices.Add(x); Turn(x, 0); return x;
        // The nearness of a point in the picture means nothing here, only its side.
        AudioStreamPlayer2D New() => this.Add(new AudioStreamPlayer2D { Attenuation = 0, MaxDistance = 1e6f, PanningStrength = 1 });
    }
    void Turn(Voice v, float dt)
    {
        if (v.Done) return; if (v.Held) { if (v.Ends) Finish(v); return; } if (v.Wait > 0) { if (v.Ends) { Finish(v); return; } v.Wait -= dt; if (v.Wait > 0) return; }
        bool here = v.Ends || (v.Flat?.Stream ?? v.Wide?.Stream) != null; if (here && v.Pace > 0 && v.Level != v.Want) v.Level = Mathf.MoveToward(v.Level, v.Want, v.Pace * dt); if (v.Ends && v.Level <= 0) { Finish(v); return; }
        float db = v.Db + Mathf.LinearToDb(Math.Max(1e-4f, v.Level)); bool plays;
        if (v.Flat is { } f) { f.VolumeDb = db; if (f.Stream == null) { if (Late(v, dt) is not { } s) return; f.Stream = s; f.Play(); Listen4Test?.Invoke(v.Name); return; } plays = f.Playing; }
        else { var w = v.Wide!; w.VolumeDb = db + 4.5f; if (w.Stream == null) { if (Late(v, dt) is not { } s) return; w.Stream = s; w.Play(); Listen4Test?.Invoke(v.Name); return; } plays = w.Playing; }
        // Without a device to play on, the engine stands still and never says that a sound is over. All of them would be heard at once when the headset is back.
        v.Played += dt * v.Pitched; if (!plays || SoundList.All[v.Name] is { Loop: false, Group: not "music" } && v.Played > (v.Flat?.Stream ?? v.Wide!.Stream).GetLength() + .5) Finish(v);
    }
    /// <summary>The sound, once it has been read. One that belongs to a moment is dropped when the moment has gone by, but a loop or a piece of music begins whenever it is there.</summary>
    AudioStream? Late(Voice v, float dt) { if (Sfx.Get(v.Name, v.Take) is { } s) return s; v.Lost += dt; if (v.Lost > .35f && SoundList.All[v.Name] is { Loop: false, Group: not "music" } || v.Lost > 20) Finish(v); return null; }
    internal void Silence() { foreach (var v in voices.ToList()) Finish(v); voices.Clear(); Now = null; }
    void Finish(Voice v)
    {
        if (v.Done) return; v.Done = true; if (v.Flat is { } f) { f.Stop(); f.Stream = null; f.StreamPaused = false; flat.Push(f); v.Flat = null; }
        if (v.Wide is { } w) { w.Stop(); w.Stream = null; w.StreamPaused = false; wide.Push(w); v.Wide = null; }
    }

    // ------------------------------------------------------------ buttons

    /// <summary>What a press on a button sounds like, if nothing else has anything to say in the same moment.</summary>
    static string Pressed(BaseButton b) => b is Button { Text: "End turn" } ? "" : b switch { Door or MenuCard => "ui_door", ActionRow => "ui_order", _ => "ui_click" };
    /// <summary>Whoever plays a sound of its own for a click says so here, so that the plain click is not heard with it.</summary>
    public static void Instead() { if (Now != null) Now.quiet = Godot.Engine.GetProcessFrames(); }
    public override void _Input(InputEvent e)
    {
        var view = GetViewport();
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } m && view.GuiGetHoveredControl() is BaseButton b)
        {
            if (b.Disabled) { if (m.Pressed) click = "ui_refuse"; }
            else if (m.Pressed == (b.ActionMode == BaseButton.ActionModeEnum.Press) && (m.Pressed || b.IsPressed())) click = Pressed(b);
        }
        else if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Enter or Key.KpEnter or Key.Space } && view.GuiGetFocusOwner() is BaseButton { Disabled: false } k) click = Pressed(k);
    }
    public override void _Process(double delta)
    {
        float dt = Math.Min((float)delta, .1f); if (click is { } c) { click = null; if (c != "" && Godot.Engine.GetProcessFrames() - quiet > 1) Sfx.Play(c); }
        // The pointer comes to rest on something that can be pressed. Under a panel that was built again it still rests on the same thing, so the place decides and not the button.
        var now = GetViewport().GuiGetHoveredControl(); if (now != under) { bool same = under != null && IsInstanceValid(under) == false && spot.HasPoint(GetViewport().GetMousePosition()); under = now; if (now is BaseButton { Disabled: false } b) { if (!same) Sfx.Play("ui_hover", gap: .07f); spot = b.GetGlobalRect(); } }
        for (int i = 0; i < voices.Count; i++) Turn(voices[i], dt); voices.RemoveAll(v => v.Done); Music.Turn(dt);
    }
    Rect2 spot;
}
