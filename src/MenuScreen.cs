using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>Everything outside a match: a planet that turns slowly in the sky, and one page at a time in front of it.</summary>
public partial class MenuScreen : Control
{
    /// <summary>The color of the menu itself, for as long as no House is chosen.</summary>
    public static readonly Color Gold = new("e8b23a");
    public Main Main = null!; public MapStage Map = null!;
    /// <summary>Opens on the New match page, for players who come from the end of a match.</summary>
    public bool Setup;
    MenuPage page = null!;

    public override void _Ready() { Map = this.Add(new MapStage { Showcase = true }).Fill().Quiet(); Resized += Room; Go(Setup ? new SetupPage() : new TitlePage()); }

    public void Go(MenuPage next)
    {
        if (page != null) { RemoveChild(page); page.QueueFree(); }
        page = next; page.Menu = this; Paint(page.Tint); this.Add(page).Fill().Quiet(); page.Appear(.2f); Room();
    }
    /// <summary>The accent of the page. On the New match page it is the color of the chosen House.</summary>
    public void Paint(Color accent) { if (Theme != null && Ui.Accent == accent) return; Ui.Accent = accent; Theme = Kit.MakeTheme(); }
    /// <summary>Moves the planet to where the page wants it, and flies to another one if it asks for that.</summary>
    public void Room() { Map.Clear = page.Sky(Size); Map.ShowWorld(page.World); }

    /// <summary>Opens a save. Returns what went wrong, or null when the match has started.</summary>
    public string? Open(string name)
    {
        try { Main.Start(LocalMatch.Load(name)); return null; }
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
    public virtual Color Tint => MenuScreen.Gold;
    public virtual World World => World.Mars;
    /// <summary>The square that the planet fills. It may run off the edge of the window.</summary>
    public virtual Rect2 Sky(Vector2 size) => new(Math.Max(size.X * .6f, Wide + Edge * 2 - 60), size.Y * .14f, size.Y * .86f, size.Y * .86f);
    /// <summary>What Enter and Escape do.</summary>
    public virtual void Enter() { }
    public virtual void Back() => Menu.Go(new TitlePage());

    protected const int Edge = 40, Wide = 980;
    /// <summary>The frame of the pages behind the title page: a way back, a title, and a column for the rest.</summary>
    protected VBoxContainer Frame(string title, int gap = 20)
    {
        var col = this.Add(Kit.Pad(Edge, 24, Edge, 32)).Fill().Add(Kit.Col(gap)); var head = col.Add(Kit.Row(8));
        head.Add(Kit.IconButton("undo", Back, "Back\nEsc", 40)); head.Add(Kit.Label(title, 30, Ui.Text, Ui.Title)); return col;
    }

    /// <summary>A panel in the style of the cards.</summary>
    protected static VBoxContainer Plate(Container into, int pad = 16) { var p = into.Add(new PanelContainer()).Grow(); p.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Glass, pad, Ui.Faint, 1, 8)); return p.Add(Kit.Col(8)); }

    /// <summary>When the player last touched a save, in words.</summary>
    protected static string When(DateTime t)
    {
        string time = t.ToShortTimeString(); int days = (DateTime.Today - t.Date).Days; var c = System.Globalization.CultureInfo.InvariantCulture;
        return days == 0 ? "Today, " + time : days == 1 ? "Yesterday, " + time : days is > 1 and < 7 ? t.ToString("dddd", c) + ", " + time : t.ToString("MMMM d, yyyy", c);
    }
    protected static HouseId Player(MatchConfig c) => c.Seats.First(s => s.Human).House;
    protected static string TurnOf(SaveInfo s) => s is { Over: false, Lesson: { } l } ? $"chapter {l.Chapter + 1} of {Guide.Chapters.Length}" : s.Over ? $"finished on turn {s.Turn}" : $"turn {s.Turn} of {s.Config!.Turns}";
}

/// <summary>A card that can be pressed as a whole. What is in Body never catches the mouse, except for buttons.</summary>
public partial class MenuCard : RichButton
{
    public readonly MarginContainer Body;
    public MenuCard() : this(() => { }) { }
    public MenuCard(Action press, string tip = "", bool on = false, Color? tint = null, int pad = 14)
    {
        TooltipText = tip; Pressed += press; var line = tint ?? Ui.Accent;
        foreach (var s in new[] { "normal", "hover", "pressed" })
            AddThemeStyleboxOverride(s, Ui.Box(on ? Ui.Panel.Lerp(line, .12f) : s == "normal" ? Ui.Glass : Ui.Raised, 0, on ? line : s == "normal" ? Ui.Faint : new Color(line, .6f), on ? 2 : 1, 8));
        AddThemeStyleboxOverride("disabled", Ui.Box(new Color(Ui.Space, .85f), 0, Ui.Faint, 1, 8));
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
