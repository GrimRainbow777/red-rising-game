using Godot;
using RedRising.Rules;

namespace RedRising;

/// <summary>
/// The curtain between the menu and a match. The animal of the House, cut in metal and without its shield, comes up out of the black while the worlds are being made behind it,
/// and sinks away as soon as the picture runs smoothly. Friends who share a screen see the pyramid of the Society, because nobody has sat down yet.
/// </summary>
public partial class Veil : ColorRect
{
    readonly Action raise = () => { }; readonly Control all = new(); bool up;
    public Veil() { }
    /// <param name="raise">Puts the match in place. It is called once the veil is closed.</param>
    public Veil(LocalMatch m, Action raise)
    {
        this.raise = raise; Music.Mood("silence", 1); Ears.Instead(); Sfx.Play("veil"); if (m.HumanSeats.Count == 1) Sfx.Play(GameScreen.Motif(m.View(m.HumanSeats[0]).Me.Id), wait: .5f); Color = Ui.Space; MouseFilter = MouseFilterEnum.Stop; var seats = m.HumanSeats; var v = m.View(seats.Count > 0 ? seats[0] : 0); bool shared = seats.Count > 1; var house = v.Me.Id;
        this.Add(all).Fill().Quiet(); var col = all.Add(new CenterContainer()).Fill().Quiet().Add(Kit.Col(0)).Quiet(); var figure = col.Add(Kit.Picture(Ui.Statue(shared ? "society" : house.ToString().ToLowerInvariant()), 400, Colors.White)); figure.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; col.Add(Kit.Gap(26));
        col.Add(Kit.Label(shared ? "The Houses gather" : "House " + Lore.Of(house).Name, 46, shared ? Ui.Text : Ui.Ink(house), Ui.Title).Centred()); col.Add(Kit.Gap(10)); var ticks = col.Add(Kit.Ticks(6)); ticks.Min(520, 6).SizeFlagsHorizontal = SizeFlags.ShrinkCenter; col.Add(Kit.Gap(12));
        col.Add(Kit.Label(m.Lesson != null ? "The tutorial" : $"{Lore.NameOf(v.Map)}, turn {v.Turn} of {v.Turns}", 18, Ui.Dim, Ui.Serif).Centred()); col.Add(Kit.Gap(30));
    }
    public override void _Ready()
    {
        this.Fill(); Modulate = Colors.Transparent; all.PivotOffsetRatio = new(.5f, .45f); all.Scale = new(1.05f, 1.05f); var t = CreateTween(); t.TweenProperty(this, "modulate", Colors.White, .28f); CreateTween().TweenProperty(all, "scale", Vector2.One, 2.4f).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic); t.TweenCallback(Callable.From(Lift));
    }
    /// <summary>Making a match holds the picture up for a moment, and the first frames after it are slow. The veil waits until some have come quickly one after the other, but never long.</summary>
    async void Lift()
    {
        await Frame(); await Frame(); raise(); ulong began = Time.GetTicksMsec(), last = began; int quick = 0; MoveToFront();
        while (Time.GetTicksMsec() - began < 700 || quick < 4 && Time.GetTicksMsec() - began < 2500) { await Frame(); if (!IsInsideTree()) return; ulong now = Time.GetTicksMsec(); quick = now - last < 50 ? quick + 1 : 0; last = now; }
        up = true; MouseFilter = MouseFilterEnum.Ignore; var t = CreateTween(); t.TweenProperty(all, "modulate", Colors.Transparent, .22f);   // The House goes first. The HC may already say its name behind the veil, and two titles would lie on each other.
        t.TweenProperty(this, "modulate", Colors.Transparent, .4f).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad); t.TweenCallback(Callable.From(QueueFree));
    }
    SignalAwaiter Frame() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    /// <summary>Nothing behind a closed veil hears a key, or a second Enter would start a second match.</summary>
    public override void _Input(InputEvent e) { if (!up && e is (InputEventMouseButton or InputEventKey { Keycode: not Key.F11 })) GetViewport().SetInputAsHandled(); }
}
