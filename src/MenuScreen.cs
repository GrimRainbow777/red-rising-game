using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Everything outside a match: a planet that turns slowly in the sky, and one page at a time in front of it.</summary>
public partial class MenuScreen : Control
{
    /// <summary>The metal of the menu itself, for as long as no House is chosen. In the Society a color is a rank, so it is none.</summary>
    public static readonly Color Plain = new("e4e4e1");
    public Main Main = null!; public MapStage Map = null!; public MenuSky Sheet { get; private set; } = null!;
    /// <summary>Opens on the New match page, for players who come from the end of a match.</summary>
    public bool Setup;
    MenuPage page = null!;

    public override void _Ready() { Map = this.Add(new MapStage { Showcase = true }).Fill().Quiet(); Sheet = this.Add(new MenuSky { Map = Map }).Fill(); Resized += Room; Go(Setup ? new SetupPage() : new TitlePage()); }

    public void Go(MenuPage next)
    {
        if (page != null) { Ears.Instead(); Sfx.Play("ui_page"); RemoveChild(page); page.QueueFree(); } else Music.Mood("title", 2, next.Pyramid ? 6.5f : 1);
        page = next; page.Menu = this; Paint(page.Tint); this.Add(page).Fill().Quiet(); page.Appear(.2f); Room(); Sheet.Turn(page.Pyramid, page.Silver, page.Night);
    }
    /// <summary>The accent of the page. On the New match page it is the color of the chosen House.</summary>
    public void Paint(Color accent) { if (Theme != null && Ui.Accent == accent) return; Ui.Accent = accent; Theme = Kit.MakeTheme(); }
    /// <summary>Moves the planet to where the page wants it, and flies to another one if it asks for that.</summary>
    public void Room() { Map.Clear = Sheet.Ball = page.Sky(Size); Map.ShowWorld(page.World); }

    /// <summary>Opens a save. Returns what went wrong, or null when the match has started.</summary>
    public string? Open(string name)
    {
        try { Main.Enter(LocalMatch.Load(name)); return null; }
        catch (Exception e) { GD.PushWarning(e.ToString()); return "This file is damaged and cannot be opened."; }
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return;
        // A button that has the focus presses itself, but Godot still sends the key on to here.
        if (k.Keycode == Key.Escape) page.Back(); else if (k.Keycode is Key.Enter or Key.KpEnter && GetViewport().GuiGetFocusOwner() is not BaseButton) page.Enter(); else return;
        GetViewport().SetInputAsHandled();
    }
}

public abstract partial class MenuPage : Control
{
    public MenuScreen Menu = null!;
    public virtual Color Tint => MenuScreen.Plain;
    public virtual World World => World.Mars;
    /// <summary>Whether the pyramid of the Colors stands before the world, how much of the color of the world is gone, and how dark its far side is.</summary>
    public virtual bool Pyramid => false; public virtual float Silver => 1; public virtual float Night => 1;
    /// <summary>The square that the planet fills. It may run off the edge of the window. Behind a page of text only the bright rim of a huge world shows at the right.</summary>
    public virtual Rect2 Sky(Vector2 size) => Rim(size, Left + Wide + 90);
    protected static Rect2 Rim(Vector2 size, float from) { float d = size.Y * 2.1f; return new(Math.Max(size.X * .80f, from), (size.Y - d) * .42f, d, d); }
    /// <summary>What Enter and Escape do.</summary>
    public virtual void Enter() { }
    public virtual void Back() => Menu.Go(new TitlePage());

    protected const int Left = 104, Wide = 1000;
    /// <summary>
    /// The frame of the pages behind the title page, set like a page of a book: the title in the lettering of the Golds, a band of ticks under it, and a column for the rest.
    /// The way back stands in the margin.
    /// </summary>
    protected VBoxContainer Frame(string title, int wide = Wide, int gap = 28)
    {
        var back = this.Add(Kit.IconButton("back", Back, "Back\nEsc", 48)); back.Position = new(38, 28);
        var col = this.Add(Kit.Col(gap)); col.SetAnchorsPreset(LayoutPreset.LeftWide); (col.OffsetLeft, col.OffsetRight, col.OffsetTop, col.OffsetBottom) = (Left, Left + wide, 28, -32);
        var head = col.Add(Kit.Col(4)); head.Add(Kit.Label(title, 38, Ui.Text, Ui.Title)); head.Add(Kit.Ticks(7)); return col;
    }

    /// <summary>A plate that floats before the sky.</summary>
    protected static VBoxContainer Plate(Container into, int pad = 16) { var p = into.Add(new PanelContainer()).Grow(); p.AddThemeStyleboxOverride("panel", Kit.Glass(pad)); return p.Add(Kit.Col(8)); }

    /// <summary>When the player last touched a save, in words.</summary>
    protected static string When(DateTime t)
    {
        string time = t.ToShortTimeString(); int days = (DateTime.Today - t.Date).Days; var c = System.Globalization.CultureInfo.InvariantCulture;
        return days == 0 ? "Today, " + time : days == 1 ? "Yesterday, " + time : days is > 1 and < 7 ? t.ToString("dddd", c) + ", " + time : t.ToString("MMMM d, yyyy", c);
    }
    protected static HouseId Player(MatchConfig c) => c.Seats.First(s => s.Human).House;
    protected static string TurnOf(SaveInfo s) => s is { Over: false, Lesson: { } l } ? $"chapter {l.Chapter + 1} of {Guide.Chapters.Length}" : s.Over ? $"finished on turn {s.Turn}" : $"turn {s.Turn} of {s.Config!.Turns}";
}

/// <summary>A plate that can be pressed as a whole. What is in Body never catches the mouse, except for buttons. The chosen one has a frame in the metal of the House, or lies on silver.</summary>
public partial class MenuCard : RichButton
{
    public readonly MarginContainer Body;
    public MenuCard() : this(() => { }) { }
    public MenuCard(Action press, string tip = "", bool on = false, Color? tint = null, int pad = 14, bool silver = false)
    {
        TooltipText = tip; Pressed += press; var line = tint ?? Ui.Accent; string kind = $"{(on ? silver ? "silver" : "on" : "off")} {line.ToRgba32()}";
        foreach (var s in new[] { "normal", "hover", "pressed" }) AddThemeStyleboxOverride(s, Kit.Shared($"plate {s} {kind}", () => on && silver ? Ui.Box(Ui.Silver) : Ui.Box(on ? Ui.Panel.Lerp(line, .10f) : new Color(1, 1, 1, s switch { "hover" => .10f, "pressed" => .16f, _ => .035f }), 0, on ? line : s == "normal" ? Ui.Faint : new Color(1, 1, 1, .7f), on ? 2 : 1)));
        AddThemeStyleboxOverride("disabled", Kit.Shared("plate off", () => Ui.Box(new Color(0, 0, 0, .3f), 0, Ui.Faint)));
        Body = this.Add(Kit.Pad(pad, pad - 4, pad, pad - 4)).Fill(); Body.MinimumSizeChanged += Fit;
    }
    void Fit() => CustomMinimumSize = new(CustomMinimumSize.X, Body.GetCombinedMinimumSize().Y);
    public override void _Ready() { Hush(this); Fit(); }
    static void Hush(Node n) { foreach (var c in n.GetChildren().OfType<Control>()) { if (c is not Button) c.Quiet(); Hush(c); } }
}

/// <summary>A small picture of a world.</summary>
public partial class WorldIcon : Control
{
    readonly float side;
    public WorldIcon() { }
    /// <param name="size">Width of the globe. The rings of Saturn reach beyond it.</param>
    public WorldIcon(World w, float size)
    {
        bool ringed = w == World.Saturn; side = ringed ? size * 2.3f : size; var look = MapArt.Of(w); var m = MapArt.Material("worldicon"); Material = m;
        m.SetShaderParameter("skin", MapArt.Now<Texture2D>(MapArt.SmallPath(look.Art))!); m.SetShaderParameter("air", new Vector3(look.Air.R, look.Air.G, look.Air.B) * look.Haze);
        m.SetShaderParameter("ball", size / side * .96f); m.SetShaderParameter("level", Math.Max(0, MathF.Log2(1024 / (MathF.PI * size)))); m.SetShaderParameter("middle", w switch { World.Mars => .60f, World.Earth => .56f, World.Venus => .68f, World.Jupiter => .30f, _ => .5f }); m.SetShaderParameter("ringed", ringed); m.SetShaderParameter("rocks", w == World.Belt);
        this.Min(ringed ? size * 1.7f : size, size).Mid().Quiet();
    }
    public override void _Draw() => DrawTextureRect(MapArt.Plain(Colors.White), new Rect2((Size - new Vector2(side, side)) / 2, new(side, side)), false);
}
