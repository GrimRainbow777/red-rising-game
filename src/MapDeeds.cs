using Godot;
using RedRising.Rules;
using Color = Godot.Color;

namespace RedRising;

/// <summary>
/// Small pictures on the map for what people do to each other without a battle: a Triumph of somebody else, Praetorians who change sides, stolen screens, a trick in a mine, a guest who travels, clans who hear the truth,
/// a lancer who kneels, and the hidden city of the Rising. They work like those in MapEvents.cs: lights and ships in the space of the globe, waves on the ground, and signs over the province.
/// </summary>
public partial class MapStage
{
    static readonly Color Royal = new(.62f, .30f, 1, 0), Snow = new(.72f, .88f, 1, 0), Gilt = new(1, .74f, .30f, 0);
    /// <summary>What happens to a House as a whole is shown in one of its provinces, on the world that the player looks at if there is one.</summary>
    Happening Homed(Happening h)
    {
        if (h.Region >= 0 || h.Kind is not (HappeningKind.Screens or HappeningKind.Hostage or HappeningKind.Oath)) return h; int whose = h.Kind == HappeningKind.Oath || h.Kind == HappeningKind.Screens && h.Attacker >= 0 ? h.Attacker : h.Defender; return h with { Region = Seat0(whose) };
    }
    /// <summary>The province of a House that stands for it: its first city, or whatever comes nearest to one. -1 when it has none.</summary>
    int Seat0(int seat) => View!.Regions.Where(r => r.Owner == seat).OrderBy(r => Lore.Regions[r.Id].World == Current ? 0 : 1).ThenBy(r => Lore.Regions[r.Id].Satellite ? 1 : 0).ThenByDescending(r => r.Id == View.Throne ? 1 : 0).ThenBy(r => r.Id).FirstOrDefault()?.Id ?? -1;
    IEnumerable<(int Region, Vector2 At)> Lands(int seat) { foreach (var r in View!.Regions) if (r.Owner == seat && Lore.Regions[r.Id].World == Current && Target(r.Id, out var at, out _, out _, out _)) yield return (r.Id, at); }

    // ------------------------------------------------------------ in the space of the globe

    void Deed(Vector2 at, float size, Vector2 x, Vector2 y)
    {
        var h = act!.What; float t = actTime, gone = MapGeo.Smooth(0, .35f, act.Length - t); Vector2 On(float a, float r) => at + x * (MathF.Cos(a) * r) + y * (MathF.Sin(a) * r); Color Light(int side) { var c = SideColor(side).Lightened(.15f).SrgbToLinear(); return new(c.R, c.G, c.B, 0); }
        switch (h.Kind)
        {
            case HappeningKind.Triumph:
            {
                // A row of torches moves up the avenue under falling petals. In the bad version it breaks apart in fire.
                float broken = h.Success ? 0 : MapGeo.Smooth(1.05f, 1.5f, t); for (int i = 0; i < 34; i++) { int e = i % 2 * 2 - 1; float u = (i / 2 / 17f + t * .16f) % 1; var p = at + new Vector2(e * 15 + e * 120 * broken * Dice(i, 41), 78 - 156 * u + 60 * broken * (Dice(i, 42) - .5f)) * tall; Lamp(p, 9, Gilt * (1.5f * gone * MapGeo.Smooth(0, .12f, u) * MapGeo.Smooth(1, .88f, u) * (1 - .8f * broken))); }
                for (int i = 0; i < 60; i++) { float u = (Dice(i, 43) + t * (.22f + .14f * Dice(i, 44))) % 1; var p = at + new Vector2((Dice(i, 45) - .5f) * 210 + 16 * MathF.Sin(t * 2 + i), -120 + 230 * u) * tall; Lamp(p, 5 + 3 * Dice(i, 46), new Color(1, .10f, .10f, 0) * (1.3f * gone * MathF.Sin(u * MathF.PI)), 24); }
                if (h.Success) Lamp(at - new Vector2(0, 40 * MapGeo.Smooth(.2f, 1.9f, t) - 20) * tall, 44, Light(h.Attacker) * (.8f * gone)); else { Boom(at, 60, Part(t, 1.05f, .8f), 4, 30); for (int i = 0; i < 6; i++) Smoulder(at + new Vector2((i - 2.5f) * 18, 0) * tall, 44, Part(t, 1.1f + .1f * i, 1.4f), i, gone); } break;
            }
            case HappeningKind.Praetorians:
            {
                // The purple ring of the guard opens, turns round, and closes again in the light of another House.
                float swing = MapGeo.Smooth(.5f, 1.4f, t); for (int i = 0; i < 40; i++) { float a = i * MathF.Tau / 40 + swing * MathF.PI, wide = size * (.40f + .16f * MathF.Sin(swing * MathF.PI)); var p = On(a, wide); Lamp(p, 13, Royal * (.95f * gone * MapGeo.Smooth(0, .3f, t - i * .006f))); if (i % 4 == 0) { var c = Spot(p, 5); var up = Spot(p - new Vector2(0, 30) * tall, 5); fleet!.Light(Fleet.Glow.Beam, c, up, Long(2.6f), Royal * (.8f * gone)); } }
                Lamp(at, 58, Light(h.Defender) * (.7f * (1 - MapGeo.Smooth(.5f, .95f, t)))); Lamp(at, 80, Light(h.Attacker) * (.62f * MapGeo.Smooth(1.0f, 1.5f, t) * gone)); break;
            }
            case HappeningKind.Mines:
            {
                // The lamps in the galleries go out one after another, and dust comes up where nobody was meant to look.
                for (int i = 0; i < 90; i++) { int arm = i % 6; float far = .10f + .55f * (i / 6 / 15f); var p = On(arm * MathF.Tau / 6 + far * 1.3f + .4f, size * far); float dies = 1.45f - far * 1.4f + .15f * Dice(i, 47), on = t < dies ? 1 : MathF.Max(0, 1 - (t - dies) * 6); Lamp(p, 7.5f, Amber * (1.6f * on * MapGeo.Smooth(0, .25f, t))); }
                for (int i = 0; i < 9; i++) Smoulder(at + new Vector2((Dice(i, 48) - .5f) * 70, 6 * i % 20) * tall, 54, Part(t, .75f + .09f * i, 1.5f), i, gone); Lamp(at, 80, Barred * (.75f * MapGeo.Smooth(.9f, 1.3f, t) * gone * (.7f + .3f * MathF.Sin(t * 9)))); break;
            }
            case HappeningKind.Hostage: Guest(h, at, t, gone, Light(h.Attacker)); break;
            case HappeningKind.Truth:
            {
                // Fires of the clans in the snow. If the word is believed, one lights the next and all of them take on a new color.
                for (int i = 0; i < 46; i++) { float r = size * .62f * MathF.Sqrt((i + .5f) / 46), a = i * 2.4f; float reach = .35f + 1.0f * r / size, on = MapGeo.Smooth(reach, reach + .2f, t); var p = On(a, r); bool first = i < 7; float lit = h.Success ? Math.Max(first ? MapGeo.Smooth(0, .3f, t) : .22f, on) : (first ? 1 : .22f) * (1 - .9f * MapGeo.Smooth(.9f, 1.5f, t)); var c = h.Success ? Amber.Lerp(Light(h.Attacker) * 1.2f, MapGeo.Smooth(1.0f, 1.5f, t - r / size * .3f)) : Amber; Lamp(p, 8 + 5 * lit, c * (1.7f * lit * gone * (.8f + .2f * MathF.Sin(t * 13 + i * 2)))); }
                for (int i = 0; i < 50; i++) { float u = (Dice(i, 49) + t * .30f) % 1; Lamp(at + new Vector2((Dice(i, 50) - .5f) * 260 + 60 * u, -110 + 210 * u) * tall, 3.4f + 2 * Dice(i, 51), Snow * (.9f * gone * MathF.Sin(u * MathF.PI)), 30); } break;
            }
            case HappeningKind.Oath:
            {
                // One small light comes in from the dark, bows down before the great one, and rises brighter than before.
                var to = at + new Vector2(0, 20) * tall; float come = MapGeo.Smooth(0, .75f, t), up = MapGeo.Smooth(1.0f, 1.35f, t); var p = to + new Vector2(-150 * (1 - come) - 20, 26 * MathF.Sin(come * MathF.PI) - 16 * up) * tall; Lamp(p, 15 + 16 * up, Colors.White.Alpha(0).Lerp(Light(h.Attacker), up) * (.8f + .3f * up)); Lamp(to + new Vector2(20, -14) * tall, 46, Light(h.Attacker) * (.8f * gone * MapGeo.Smooth(0, .3f, t)));
                for (int i = 0; i < 26; i++) { float a = i * MathF.Tau / 26; Lamp(On(a, size * .36f), 7, Gilt * (1.2f * gone * MapGeo.Smooth(.2f + .02f * i, .4f + .02f * i, t))); } break;
            }
        }
    }
    /// <summary>A guest flies from one House to another with an escort, or home again. One flees by night with searchlights behind, and one never arrives anywhere.</summary>
    void Guest(Happening h, Vector2 host, float t, float gone, Color light)
    {
        bool away = h.Detail is "home" or "escaped", flees = h.Detail == "escaped"; int from = Seat0(h.Attacker); Vector2 other = from >= 0 && from != h.Region && Target(from, out var spot, out _, out _, out _) && Lore.Regions[from].World == Current ? spot : host + new Vector2(host.X > Disc.X ? -1 : 1, -.62f) * 330 * tall; if (h.Detail == "killed") { Lamp(host, 34, light * (1.0f * (1 - MapGeo.Smooth(.75f, .85f, t)))); if (t > .8f) { Lamp(host, 74, Barred * (2 * gone * MathF.Exp(-(t - .8f) * 1.6f))); for (int i = 0; i < 4; i++) Smoulder(host, 36, Part(t, .85f + .12f * i, 1.4f), i, gone); } return; }
        var (a, b) = away ? (host, other) : (other, host); Vector2 On(float u) => a.Lerp(b, u) - new Vector2(0, MathF.Sin(u * MathF.PI) * Math.Min(110 * tall, a.DistanceTo(b) * .30f)); float g = MapGeo.Smooth(.05f, flees ? 1.5f : 1.95f, t); var p = On(g); var d = On(Math.Min(1, g + .01f)) - On(Math.Max(0, g - .01f)); var way = new Vector3(d.X, -d.Y, 0); float shown = MapGeo.Smooth(0, .2f, t) * MapGeo.Smooth(1, .93f, g);
        if (way != default && shown > 0) { fleet!.Ship(ShipKind.Yacht, Spot(p, 60), way, new(0, .6f, .8f), Long(74) * shown, OwnerPaint(h.Attacker), 1.3f, seed: .4f); if (!flees) foreach (int e in new[] { -1, 1 }) fleet.Ship(ShipKind.Ripwing, Spot(p + new Vector2(-d.Y, d.X).Normalized() * e * 44 * tall - d.Normalized() * 34 * tall, 56), way, new(0, .6f, .8f), Long(30) * shown, OwnerPaint(away ? h.Defender : h.Attacker), 1.2f, seed: .3f + .2f * e); }
        for (int i = 1; i < 22; i++) { float back = g - i * .012f; if (back > 0) Lamp(On(back), 13 - i * .45f, light * (1.1f * shown * (1 - i / 22f)), 50); } Lamp(a, 26, light * (1.1f * (1 - g))); Lamp(b, 26 + 26 * MapGeo.Smooth(.9f, 1, g), light * (gone * (.5f + 1.2f * MapGeo.Smooth(.85f, 1, g))));
        if (flees) for (int i = 0; i < 4; i++) { float s = MathF.Sin(t * (2.1f + .5f * i) + i * 1.7f); var c = Spot(host + new Vector2((i - 1.5f) * 16, 8) * tall, 6); fleet!.Light(Fleet.Glow.Beam, c, Spot(host + new Vector2((i - 1.5f) * 40 + s * 70, -120) * tall, 40), Long(5), new Color(.8f, .9f, 1, 0) * (.8f * gone)); }
    }

    (World World, Image? Picture) chart;
    /// <summary>Whether there is water under a point of the picture, as the small map of the world shows it. Nobody hangs a lamp over a lake.</summary>
    bool Wet(Vector2 at)
    {
        if (built is not { } w || !PointAt(at, out var la, out var lo)) return false;
        if (chart.World != w || chart.Picture == null) { var i = MapArt.Now<Texture2D>(MapArt.SmallPath(MapArt.Of(w).Art))?.GetImage(); if (i == null || i.IsEmpty()) return false; if (i.IsCompressed()) i.Decompress(); chart = (w, i); }
        var p = chart.Picture!; double across = lo / Math.Tau + .5; var c = p.GetPixel((int)((across - Math.Floor(across)) * p.GetWidth()) % p.GetWidth(), Math.Clamp((int)((.5 - la / Math.PI) * p.GetHeight()), 0, p.GetHeight() - 1)); return c.B > c.R * 1.8f && c.B > c.G * 1.12f;
    }

    /// <summary>The hidden city: hundreds of lamps under the rock. It comes up into the light, or it is stormed street by street, or one bomb falls and the ground sinks.</summary>
    void HiddenCity(Vector2 at, float size, Vector2 x, Vector2 y)
    {
        var h = act!.What; float t = actTime, gone = MapGeo.Smooth(0, .4f, act.Length - t); bool city = h.Detail.EndsWith("city"), rises = h.Detail.StartsWith("rise"), bomb = h.Detail.StartsWith("bomb"); const float fall = 1.15f; int n = (city ? 210 : 46) / (Settings.LowGraphics ? 2 : 1); float wide = size * (city ? .62f : .24f);
        for (int i = 0; i < n; i++)
        {
            // The lamps lie along streets, so that one sees a town and not a cloud.
            int street = i % 9; float along = (Dice(i, 81) - .5f) * 2, cross = (street - 4) / 4.5f; var q = street % 2 == 0 ? new Vector2(along, cross) : new Vector2(cross, along); if (q.LengthSquared() > 1) q *= .7f; float r = q.Length(), lit; Color c = Amber;
            if (rises) { lit = MapGeo.Smooth(.1f + .9f * r, .3f + 1.0f * r, t); c = Amber.Lerp(Barred, .55f * MapGeo.Smooth(1.4f, 2.2f, t)); q *= .55f + .45f * MapGeo.Smooth(0, 1.4f, t); } else if (bomb) { lit = MapGeo.Smooth(0, .3f, t) * (t < fall + .05f + .22f * r ? 1 : 0); } else { float dies = .7f + 1.7f * (q.X * .5f + .5f) + .25f * Dice(i, 82); lit = MapGeo.Smooth(0, .3f, t) * (t < dies ? 1 : 0); if (t - dies is > 0 and < .5f && i % 5 == 0) Boom(at + (x * q.X + y * q.Y) * wide, 20 + 12 * Dice(i, 83), (t - dies) / .5f, i); }
            if (lit > 0 && at + (x * q.X + y * q.Y) * wide is var spot && !Wet(spot)) Lamp(spot, 6 + 3.5f * Dice(i, 84), c * (1.5f * lit * gone * (.85f + .15f * MathF.Sin(t * 6 + i))));
        }
        if (bomb)
        {
            float g = Part(t, .25f, fall - .25f); if (g is > 0 and < 1) { var p = at - new Vector2(70, 420) * tall * (1 - g * g); Lamp(p, 26, new Color(1, .92f, .8f, 0) * 2, 60 * (1 - g)); fleet!.Light(Fleet.Glow.Beam, Spot(p, 60 * (1 - g)), Spot(p - new Vector2(20, 120) * tall * (.3f + g), 60), Long(5), new Color(1, .75f, .5f, 0) * 1.4f); }
            float f = t - fall; if (f > 0) { Lamp(at, 330, new Color(1, .85f, .65f, 0) * (2.4f * MathF.Exp(-f * 4.2f)), 20); Boom(at, city ? 150 : 96, Math.Min(.99f, f / 1.3f), 3, 24); for (int i = 0; i < 12; i++) Smoulder(at + new Vector2((Dice(i, 85) - .5f) * (city ? 190 : 90), (Dice(i, 86) - .5f) * 40) * tall, 80, Part(t, fall + .08f * i, 1.8f), i, gone); }
        }
        else if (!rises) { var paint = OwnerPaint(h.Attacker); var shot = SideColor(h.Attacker).SrgbToLinear().Lerp(Colors.White, .3f).Alpha(0); for (int i = 0; i < 9; i++) { float g = Part(t, .10f * i, 2.0f); if (g is <= 0 or >= 1) continue; Vector2 On(float s) => at + new Vector2(Mathf.Lerp(-460, 480, s), -150 + (i % 3 - 1) * 46 + 420 * s * (1 - s) * .8f) * tall; var p = On(g); var d = On(g + .01f) - p; fleet!.Ship(i % 3 == 0 ? ShipKind.Shuttle : ShipKind.Assault, Spot(p, 60), new Vector3(d.X, -d.Y, 0), new Vector3(0, .6f, .8f), Long(i % 3 == 0 ? 36 : 28), paint, 1.5f, seed: .1f * i + .05f); if (g is > .25f and < .75f && (int)(t * 26 + i) % 2 == 0) fleet.Light(Fleet.Glow.Beam, Spot(p, 58), Spot(at + new Vector2((Dice((int)(t * 26), i) - .5f) * 90 + (g - .5f) * 180, (Dice(i, (int)(t * 26)) - .5f) * 80) * tall, 5), Long(2.6f), shot * 2); } for (int i = 0; i < 12; i++) Smoulder(at + (x * (i / 6f - 1) + y * (Dice(i, 87) - .5f)) * wide * .8f, 60, Part(t, .9f + .13f * i, 1.7f), i, gone); }
        else for (int i = 0; i < 8; i++) { float a = i * MathF.Tau / 8 + .3f, s = MapGeo.Smooth(1.0f + .05f * i, 2.0f, t); if (s <= 0) continue; var p = at + (x * MathF.Cos(a) + y * MathF.Sin(a)) * wide * (.2f + 1.1f * s) - new Vector2(0, 60 * s) * tall; var d = (x * MathF.Cos(a) + y * MathF.Sin(a)) * 10 - new Vector2(0, 5); fleet!.Ship(i % 3 == 0 ? ShipKind.Hauler : ShipKind.Shuttle, Spot(p, 40), new Vector3(d.X, -d.Y, .2f), new(0, .6f, .8f), Long(26) * MapGeo.Smooth(0, .2f, s) * gone, Paint.Rising, 1.3f, seed: .12f * i); }
    }

    /// <summary>A bargain with the hidden city: one light comes down to it and stays a while, and then its lamps leave in long rows, each to another side, until nothing is left.</summary>
    void Terms(Vector2 at, float size, Vector2 x, Vector2 y)
    {
        var h = act!.What; float t = actTime / act.Length, gone = MapGeo.Smooth(1, .9f, t); bool city = h.Detail.EndsWith("city"); int n = (city ? 170 : 54) / (Settings.LowGraphics ? 2 : 1); float wide = size * (city ? .50f : .26f); var own = SideColor(h.Attacker).Lightened(.15f).SrgbToLinear().Alpha(0);
        for (int i = 0; i < n; i++)
        {
            int street = i % 9, row = i % 4; float along = (Dice(i, 81) - .5f) * 2, cross = (street - 4) / 4.5f; var q = street % 2 == 0 ? new Vector2(along, cross) : new Vector2(cross, along); if (q.LengthSquared() > 1) q *= .7f;
            float late = i / (float)n, go = MapGeo.Smooth(.42f + .22f * late, .74f + .26f * late, t); var way = Vector2.FromAngle(row * MathF.Tau / 4 + .5f); var road = way * (.3f + 2.4f * go) + way.Orthogonal() * (.16f * MathF.Sin(go * 5 + row)); q = q.Lerp(road, MapGeo.Smooth(0, .35f, go));
            float lit = MapGeo.Smooth(0, .12f, t - .06f * q.Length()) * MapGeo.Smooth(1, .7f, go); if (lit > 0 && at + (x * q.X + y * q.Y) * wide is var spot && !Wet(spot)) Lamp(spot, 6 + 3.5f * Dice(i, 84), Amber * (1.6f * lit * gone * (.85f + .15f * MathF.Sin(actTime * 6 + i))));
        }
        float come = MapGeo.Smooth(.04f, .30f, t), leave = MapGeo.Smooth(.62f, .95f, t); Lamp(at - new Vector2(0, 130 * (1 - come) + 90 * leave) * tall, 24, own * (1.5f * MapGeo.Smooth(0, .1f, t) * (1 - leave)), 40 * (1 - come)); Lamp(at, 60, Amber.Lerp(own, .4f) * (.55f * come * (1 - leave)));
    }

    // ------------------------------------------------------------ on the ground

    void DrawDeed(Layer l, Happening h, Vector2 at, float size, Vector2 x, Vector2 y, float t)
    {
        var mine = SideColor(h.Attacker); var theirs = SideColor(h.Defender); switch (h.Kind)
        {
            case HappeningKind.Triumph: Put(l, Fx.Rays, at, size * 1.05f, mine.Lerp(Crown, .4f).Darkened(.45f), Part(t, 0, 2.2f), 2); if (h.Success) Put(l, Fx.Ring, at, x * size, y * size, mine, Part(t, 1.2f, .9f)); else Put(l, Fx.Pulse, at, x * size, y * size, Ui.RebelRed, Part(t, 1.05f, 1.2f)); break;
            case HappeningKind.Praetorians: Put(l, Fx.Ring, at, x * size * .8f, y * size * .8f, theirs, Part(t, .15f, .6f)); Put(l, Fx.Rays, at, size * 1.5f, new Color("6a3fb0"), Part(t, .45f, 1.1f), 3); Put(l, Fx.Wave, at, x * size * 1.2f, y * size * 1.2f, mine.Darkened(.5f), Part(t, 1.0f, 1.0f)); break;
            case HappeningKind.Mines: for (int i = 0; i < 2; i++) Put(l, Fx.Pulse, at, x * size * 1.05f, y * size * 1.05f, Ui.RebelRed, Part(t, .85f + i * .3f, 1.0f)); break;
            case HappeningKind.Hostage: if (h.Detail == "killed") Put(l, Fx.Pulse, at, x * size, y * size, Ui.RebelRed, Part(t, .8f, 1.3f)); else if (h.Detail == "sent") Put(l, Fx.Ring, at, x * size * .8f, y * size * .8f, mine, Part(t, 1.6f, .7f)); break;
            case HappeningKind.Truth: if (h.Success) Put(l, Fx.Wave, at, x * size * 1.25f, y * size * 1.25f, mine.Darkened(.5f), Part(t, .95f, 1.1f)); else Put(l, Fx.Ring, at, x * size * .8f, y * size * .8f, Ui.Dim, Part(t, 1.0f, .8f)); break;
            case HappeningKind.Oath: Put(l, Fx.Rays, at, size * 1.0f, mine.Lerp(Crown, .3f).Darkened(.45f), Part(t, .95f, .85f), 2); break;
        }
    }
    void DrawHidden(Layer l, Happening h, Vector2 at, float size, Vector2 x, Vector2 y, float t)
    {
        if (h.Detail.StartsWith("rise")) { for (int i = 0; i < 2; i++) Put(l, Fx.Pulse, at, x * size * 1.2f, y * size * 1.2f, Ui.RebelRed, Part(t, .9f + .4f * i, 1.4f)); if (h.Success) Put(l, Fx.Wave, at, x * size * 1.3f, y * size * 1.3f, Ui.RebelRed, Part(t, 1.7f, 1.1f)); }
        else if (h.Detail.StartsWith("bomb")) { Put(l, Fx.Flash, at, x * size * 1.3f, y * size * 1.3f, new("ffd9a8"), Part(t, 1.13f, .8f)); for (int i = 0; i < 2; i++) Put(l, Fx.Ring, at, x * size * (1.5f - .4f * i), y * size * (1.5f - .4f * i), new("ffb070"), Part(t, 1.18f + .16f * i, 1.1f)); Put(l, Fx.Shade, at, x * size * .55f, y * size * .55f, Colors.Black, Math.Min(Part(t, 1.6f, .6f), Part(act!.Length - t, 0, .4f))); }
        else { Put(l, Fx.Ring, at, x * size, y * size, new("ff8a40"), Part(t, 2.3f, .8f)); Put(l, Fx.Sparks, at, size, new("ffa050"), Part(t, .9f, 1.2f), 5); }
    }

    // ------------------------------------------------------------ signs over the map

    void SignDeed(Layer l, Happening h)
    {
        float t = actTime, into = MapGeo.Smooth(0, .2f, t), gone = MapGeo.Smooth(act!.Length, act.Length - .25f, t); if (h.Kind == HappeningKind.Screens)
        {
            // Near the edge of the picture the screen hangs under the name. None hangs over another.
            var full = new List<Vector2>(); foreach (var (region, spot) in Lands(h.Attacker >= 0 ? h.Attacker : h.Defender)) { bool below = spot.Y < 140; var on = spot + new Vector2(0, below ? 122 : -84); if (full.Any(f => Math.Abs(f.X - on.X) < 126 && Math.Abs(f.Y - on.Y) < 84)) continue; full.Add(on); Screen(l, on, below, h, t - .05f * (region % 5), into * gone); } return;
        }
        if (h.Region < 0 || !Target(h.Region, out var at, out _, out _, out _)) return; void Icon(string name, Color c, float r, Vector2 off, float a) => l.DrawTextureRect(MapArt.Smooth(Ui.Icon(name)), new Rect2(at + off - new Vector2(r, r), 2 * r * Vector2.One), false, c.Alpha(a * gone));
        var mine = SideColor(h.Attacker).Lightened(.2f); switch (h.Kind)
        {
            case HappeningKind.Praetorians: { float turn = MapGeo.Smooth(.7f, 1.2f, t); Icon("praetorian", SideColor(h.Defender).Lightened(.2f).Lerp(mine, turn), 34 * (1 + .25f * MathF.Sin(turn * MathF.PI)), new(0, -84 - 12 * MathF.Sin(turn * MathF.PI)), into); break; }
            case HappeningKind.Triumph: Icon("triumph", h.Success ? mine : mine.Lerp(Ui.Mute, MapGeo.Smooth(1.1f, 1.5f, t)), 32, new(0, -88 + (h.Success ? 0 : 20 * MapGeo.Smooth(1.1f, 1.7f, t))), into); break;
            case HappeningKind.Mines: Icon(GameScreen.Means(h.Detail), Ui.RebelRed.Lightened(.15f), 30, new(0, -82), MapGeo.Smooth(.8f, 1.1f, t)); break;
            case HappeningKind.Oath: if (h.Attacker >= 0) Sign(l, h.Attacker, at + new Vector2(0, -84), 24, into * gone); break;
            case HappeningKind.Truth: Icon("truth", h.Success ? mine : Ui.Mute, 28, new(0, -84), into); break;
        }
    }
    /// <summary>A holoCan over a province. It shows the sign of the Society, the picture tears, and then there is the crest of whoever has bought it, a curve that rises instead of falling, nothing at all, or the helm.</summary>
    void Screen(Layer l, Vector2 at, bool below, Happening h, float t, float shown)
    {
        if (shown <= 0 || t <= 0) return; const float w = 60, tall = 34; var box = new Rect2(at - new Vector2(w, tall), new Vector2(w, tall) * 2); bool torn = t is > .55f and < 1.0f; box.Position += new Vector2(torn ? 5 * MathF.Sin(t * 61) : 0, 0); var mid = box.GetCenter(); Color White(float a) => new(1, 1, 1, a * shown);
        bool rising = h.Detail == "steal" && t > .75f && (h.Success || t < 1.15f), dark = h.Detail == "black" && t > .75f, sold = h.Detail == "buy" && t > .75f; if (!below) l.DrawLine(mid + new Vector2(0, tall + 4), at + new Vector2(0, 80), White(.5f), 1);
        l.DrawRect(box.Grow(4), Colors.Black.Alpha(.94f * shown)); if (rising) l.DrawRect(box, new Color("2c0608").Alpha(shown)); 
        if (dark) { float shut = MapGeo.Smooth(.75f, .95f, t); if (shut < 1) l.DrawRect(new(mid - new Vector2(w * (1 - shut), 1), new(2 * w * (1 - shut), 2)), White(1)); else HcSign.Paint(l, Channel.Society, mid, 17, White(.34f * MapGeo.Smooth(1.1f, 1.5f, t))); }
        else if (rising) l.DrawTextureRect(MapArt.Smooth(Ui.Mark("rising")), new Rect2(mid - new Vector2(30, 30), new(60, 60)), false, Ui.RebelRed.Lightened(.1f + .2f * MathF.Sin(t * 14)).Alpha(shown));
        else if (sold)
        {
            // The House puts its own sign between the wings, where the pyramid was.
            float open = MapGeo.Smooth(.8f, 1.2f, t); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) l.DrawLine(mid + new Vector2(s * (27 - i * 5), -9 + i * 8), mid + new Vector2(s * (27 - i * 5 + (25 - i * 5) * open), -9 + i * 8), White(.9f), 1.6f, true); Shield.Paint(l, IdOf(h.Attacker), mid + new Vector2(0, 1), 46, shown);
        }
        else if (h.Detail == "bend")
        {
            // A curve of approval. When the writers bend the news, a fall becomes a rise.
            bool fell = t <= .8f || !h.Success && t > 1.4f; const int n = 8; var line = new Vector2[n]; for (int i = 0; i < n; i++) { float u = i / (n - 1f), good = 16 * (1 - 2 * u) + 5 * MathF.Sin(u * 9), bad = -14 + 28 * u + 5 * MathF.Sin(u * 7 + 1); line[i] = box.Position + new Vector2(10 + (2 * w - 20) * u, tall + (fell ? bad : good)); } for (float x = 10; x <= 2 * w - 10; x += 5) l.DrawRect(new(box.Position + new Vector2(x, 2 * tall - 9), new(1, 5)), White(.45f)); l.DrawPolyline(line, fell ? Ui.RebelRed.Alpha(shown) : White(1), 3, true);
        }
        else HcSign.Paint(l, Channel.Society, mid, 17, White(1));
        for (float y = box.Position.Y + 2; y < box.End.Y; y += 4) l.DrawRect(new(box.Position.X, y, 2 * w, 1), Colors.Black.Alpha(.22f * shown)); l.DrawRect(box, (rising ? Hc.Live : Ui.Silver).Alpha(.85f * shown), false, 1.2f);
    }
    /// <summary>The sign of the Rising over a hidden city that has come up into the light.</summary>
    void Raised(Layer l, Vector2 at) { float t = actTime, up = MapGeo.Smooth(.9f, 1.8f, t), r = 38 * (1 + .06f * MathF.Max(0, MathF.Sin(t * 10))); l.DrawTextureRect(MapArt.Smooth(Ui.Icon("rising")), new Rect2(at + new Vector2(-r, -r - 20 - 62 * up), 2 * r * Vector2.One), false, Ui.RebelRed.Lightened(.12f).Alpha(up * MapGeo.Smooth(act!.Length, act.Length - .3f, t))); }
}
