using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>The words of the people: whoever the pointer meets says something in the voice of their Color. A click hears more, and in the streets somebody speaks up now and then without being asked.</summary>
public partial class CityHud
{
    const float Reach = 130; const int Wide = 320, Band = 30;
    CityLife.Passer? talker; PanelContainer bubble = null!; string words = ""; float left, wait, idle; int asked; bool held; Vector2 mouth; float voiced; readonly List<string> heard = [];

    static readonly Dictionary<string, Color> tints = new() { ["White"] = new("f1ede2"), ["Yellow"] = new("e8cf5a"), ["Green"] = new("74c47c"), ["Violet"] = new("bf93e6"), ["Orange"] = new("ee9440"), ["Brown"] = new("bd9468"), ["Obsidian"] = new("b4c2d6"), ["Pink"] = new("f2a7b8"), ["Child"] = new("d9cdb8") };
    static Color Tint(string voice) => tints.TryGetValue(voice, out var t) ? t : Ui.Of(Enum.Parse<Rules.Color>(voice));
    static string Trade(string figure, string voice) => figure.Split('_') switch
    {
        ["miner", ..] => "Red miner", ["docker", ..] => "Orange dock hand", ["mine", ..] => "Gray mine guard", ["palace", ..] => "Praetorian", ["trooper", ..] => "Gray soldier", ["gold", "knight", ..] => "Gold in armor", ["gold", "officer", ..] => "Gold officer", ["blue", ..] => "Blue pilot",
        ["copper", ..] => "Copper clerk", ["silver", ..] => "Silver merchant", ["green", ..] => "Green engineer", ["yellow", ..] => "Yellow doctor", ["violet", ..] => "Violet artist", ["orange", ..] => "Orange mechanic", ["brown", ..] => "Brown servant", ["child", ..] => "Child", ["red", "man"] => "Red man", ["red", ..] => "Red woman", _ => voice,
    };

    /// <summary>What the city knows about the place where somebody stands.</summary>
    string[] Here(CityPlan plan, Vector3 feet)
    {
        var p = new Vector2(feet.X, feet.Z); var zone = plan.Blocks.Where(b => b.Mid.DistanceTo(p) < Math.Max(b.Wide, b.Deep) * .72f + 3).OrderBy(b => b.Mid.DistanceTo(p)).Select(b => (Zone?)b.Zone).FirstOrDefault() ?? plan.Spots.Where(s => new Vector2(s.At.X, s.At.Z).DistanceTo(p) < s.Radius + 6).OrderBy(s => s.Radius).Select(s => (Zone?)s.Zone).FirstOrDefault();
        bool under = plan.Look.Under, deck = plan.Look.Site == Site.Deck; string[] t = [zone?.ToString().ToLowerInvariant() ?? "plain", under ? "under" : deck ? "space" : "sky"]; return under && zone is Zone.Middle or Zone.High ? [t[0], t[1], "low"] : t;
    }
    /// <summary>Somebody opens their mouth. Nth counts how often this person was asked.</summary>
    void Speak(CityLife.Passer who, int nth, float stay)
    {
        if (plan == null || CityLife.Voice(who.Figure) is not { } voice || Speech.Say(voice, Speech.Around(v, region, voice, Here(plan, who.Feet(stage.Clock))), who.Id, v.Turn, nth, heard) is not { } line) { Hush(); return; }
        heard.Remove(line); heard.Add(line); if (heard.Count > 24) heard.RemoveAt(0); line = line.Replace('\'', '’'); stage.Sound.Speak(voice, who.Figure, who.Id, stay < 4 ? .16f : 0); (talker, words, left, asked) = (who, line, stay, nth); voiced = search = 0; fresh = true; bubble.Clear(); tint = Tint(voice);
        // A band in the color of the speaker carries the Sigil, and the line to the mouth hangs from it.
        var row = bubble.Add(Kit.Row(0)).Quiet(); var band = row.Add(new PanelContainer()).Quiet().Min(Band); band.AddThemeStyleboxOverride("panel", Kit.Shared($"voice {tint.ToRgba32()}", () => Ui.Box(tint))); if (voice != "Child") { var sign = band.Add(Kit.Icon(voice.ToLowerInvariant(), 22, Ui.Onyx)); (sign.SizeFlagsVertical, sign.SizeFlagsHorizontal) = (SizeFlags.ShrinkBegin, SizeFlags.ShrinkCenter); sign.CustomMinimumSize = new(22, 38); }
        var col = row.Add(Kit.Pad(13, 8, 14, 10).Quiet()).Add(Kit.Col(2)).Quiet(); var head = col.Add(Kit.Row(8)).Quiet(); RichTip.Etch(head.Add(Kit.Label(Trade(who.Figure, voice), 14, tint, Ui.CondSemi)).Quiet()).Grow(); more = head.Add(Kit.Icon("click", 15, new(Ui.Onyx, .75f)));
        float full = Ui.SerifItalic.GetStringSize($"“{line}”", fontSize: 17).X + 2; var say = col.Add(Kit.Label($"“{line}”", 17, Ui.Onyx, Ui.SerifItalic, full > Wide)).Min(Math.Min(full, Wide)).Quiet(); say.AddThemeConstantOverride("line_spacing", 2);
    }
    Color tint; Control? more;
    void Hush() { if (talker != null) stage.Sound.Hush(); talker = null; held = false; if (bubble != null) bubble.Visible = false; }

    /// <summary>The pointer is over the city. Says whether it rests on a person, or on the one who is speaking.</summary>
    bool Meet(Vector2 at, Vector3? ground, (Vector3 From, Vector3 Way) ray)
    {
        held = false; if (stage.Life is not { } life || stage.Eye is not { } eye || eye.Away > Reach * 1.3f || spots.Any(s => s.Value.Alpha > .2f && Hits(s.Key, s.Value.At, at)) || menu.Visible && menu.GetRect().HasPoint(at)) return false;
        var met = life.Met(ray.From, ray.Way, Math.Min(Reach, ground is { } g ? g.DistanceTo(ray.From) + 1.5f : Reach), stage.Clock); if (met is { } m && Screened(ray.From, m.Feet + new Vector3(0, 1.2f, 0))) met = null;
        // They walk on while they speak, so whoever has been met keeps the word until the pointer goes away.
        if (met == null) { if (talker == null || bubble.Modulate.A < .1f || mouth.DistanceTo(at) > 34) return false; } else if (talker == null || met.Value.Who.Id != talker.Id && (asked == 0 || mouth.DistanceTo(at) > 34)) { Speak(met.Value.Who, 0, 3); wait = .16f; }
        if (talker == null) return false; Gone(); mouse = at; held = true; stage.MouseDefaultCursorShape = CursorShape.PointingHand; return true;
    }
    /// <summary>A click on somebody asks for another word.</summary>
    bool Ask() { if (!held || talker == null) return false; Speak(talker, asked + 1, 9); wait = 0; return true; }

    void Chat(CityCamera cam, float dt, float ready, Vector2 pixels)
    {
        if (ready < .5f) { Hush(); return; }
        if (talker == null) { idle += dt; if (idle > 5 && cam.Away < 60) { idle = -Random.Shared.NextSingle() * 6; Pipe(cam, pixels); } if (talker == null) return; }
        wait -= dt; if (!held) left -= dt; else left = Math.Max(left, 1.6f); if (left <= 0) { Hush(); idle = Math.Min(idle, 0); return; }
        var at = talker!.Head(stage.Clock) + new Vector3(0, .12f, 0); var room = stage.Clear; mouth = cam.UnprojectPosition(talker.Head(stage.Clock) - new Vector3(0, .7f, 0)) / pixels; var p = cam.UnprojectPosition(at) / pixels; if (cam.IsPositionBehind(at) || !new Rect2(room.Position, room.Size).Grow(20).HasPoint(p) || cam.GlobalPosition.DistanceTo(at) > Reach + 30) { Hush(); return; }
        voiced = MapGeo.Damp(voiced, left < .4f ? 0 : wait <= 0 ? 1 : 0, 14, dt); bubble.Visible = true; bubble.Modulate = new(1, 1, 1, voiced * shown); bubble.Size = bubble.GetCombinedMinimumSize(); var s = bubble.Size;
        // The band stands over the head, and the words run on to the right of it.
        Rect2 Spot(Vector2 by) => new((new Vector2(p.X - Band / 2f, p.Y - s.Y - 34) + by).Clamp(room.Position, (room.End - s).Max(room.Position)).Round(), s); if (more != null) more.Modulate = new(1, 1, 1, held ? 1 : 0);
        if ((search -= dt) <= 0) { search = .2f; goal = Free(cam, pixels, at, Spot); } aside = fresh ? goal : new(MapGeo.Damp(aside.X, goal.X, 7, dt), MapGeo.Damp(aside.Y, goal.Y, 7, dt)); fresh = false;
        tip = p; bubble.Position = Spot(aside).Position; if (title.Visible && title.GetRect().Intersects(bubble.GetRect())) bubble.Position = bubble.Position with { X = title.GetRect().End.X + 8 };
    }
    Vector2 tip, aside, goal; float search; bool fresh;
    /// <summary>How far the words move away from their place over the head, so that they hide no face of somebody who stands nearer than the speaker.</summary>
    Vector2 Free(CityCamera cam, Vector2 pixels, Vector3 speaker, Func<Vector2, Rect2> spot)
    {
        var eye = cam.GlobalPosition; float far = eye.DistanceTo(speaker); var faces = new List<Rect2>(); var size = spot(default).Size;
        if (stage.Life is { } life) foreach (var (who, feet) in life.Near(eye, Math.Min(far + 1, 60), stage.Clock))
        {
            if (who.Id == talker!.Id || cam.IsPositionBehind(feet)) continue; var top = who.Head(stage.Clock); var a = cam.UnprojectPosition(top) / pixels; float r = a.DistanceTo(cam.UnprojectPosition(top - new Vector3(0, .34f, 0)) / pixels) * .5f; if (r > 3) faces.Add(new(a - new Vector2(r, 0), new(2 * r, 2 * r)));
        }
        if (faces.Count == 0) return default; var best = default(Vector2); float least = float.MaxValue;
        foreach (float up in new[] { 0, 28, 60, 100, 150 }) foreach (float x in new[] { 0, -.22f, .22f, -.44f, .44f })
        {
            var by = new Vector2(x * size.X, -up); var box = spot(by).Grow(3); float cost = by.Length() * .02f - (by == goal ? 1 : 0); foreach (var f in faces) cost += 40 * box.Intersection(f).Area / f.Area; if (cost < least) (least, best) = (cost, by);
        }
        return best;
    }
    /// <summary>Somebody near the middle of the picture speaks without being asked.</summary>
    void Pipe(CityCamera cam, Vector2 pixels)
    {
        if (stage.Life is not { } life || hot != null && card.Visible || open != null) return; var room = stage.Clear.Grow(-90); var near = life.Near(cam.GlobalPosition, 46, stage.Clock).Where(x => x.Feet.DistanceTo(cam.GlobalPosition) > 6 && !cam.IsPositionBehind(x.Feet) && room.HasPoint(cam.UnprojectPosition(x.Feet) / pixels)).ToList();
        for (int i = 0; i < 6 && near.Count > 0; i++) { var (who, feet) = near[Random.Shared.Next(near.Count)]; if (Screened(cam.GlobalPosition, feet + new Vector3(0, 1.4f, 0))) continue; Speak(who, 0, 6); wait = 0; return; }
    }
    /// <summary>The thin line from the words down to the head of the one who says them, in the color of the speaker.</summary>
    void Leash()
    {
        if (talker == null || !bubble.Visible) return; var r = bubble.GetRect(); float a = bubble.Modulate.A; if (tip.Y < r.End.Y + 6) return; var from = new Vector2(Math.Clamp(tip.X, r.Position.X + Band / 2f, r.End.X - Band / 2f), r.End.Y); if (from.X < r.Position.X + Band * 2) from.X = r.Position.X + Band / 2f; var to = tip - new Vector2(0, 3);
        this.Thread(from, to, new(tint.Lerp(Colors.White, .25f), a), 1.6f); DrawCircle(to, 4, new(0, 0, 0, .5f * a), true, -1, true); DrawCircle(to, 2.6f, new(tint.Lerp(Colors.White, .25f), a), true, -1, true);
    }
#if DEBUG
    /// <summary>Where the nth nearest person whose Color begins with this name is in the picture.</summary>
    public Vector2? Face4Test(string voice, int n) => stage.Life is not { } life || stage.Eye is not { } cam ? null : life.Near(cam.GlobalPosition, Reach, stage.Clock).Where(x => CityLife.Voice(x.Who.Figure)!.StartsWith(voice) && !cam.IsPositionBehind(x.Feet)).Select(x => (x.Feet, At: cam.UnprojectPosition(x.Feet + new Vector3(0, 1, 0)) / GetViewport().GetFinalTransform().Scale)).Where(x => stage.Clear.HasPoint(x.At) && !Screened(cam.GlobalPosition, x.Feet + new Vector3(0, 1.2f, 0))).OrderBy(x => x.Feet.DistanceTo(cam.GlobalPosition)).Select(x => (Vector2?)x.At).ElementAtOrDefault(n);
    public string Words4Test => talker == null ? "nobody speaks" : $"{Trade(talker.Figure, CityLife.Voice(talker.Figure)!)}: {words}";
#endif
}
