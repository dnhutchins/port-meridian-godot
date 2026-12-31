using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
namespace PortMeridian;

/// The HUD, as the browser game's page has it (index.html, style.css): its own code goes on writing the texts, by their names there, and here they are shown.
public partial class Hud : Control
{
    internal static readonly Color Pane = new(9 / 255f, 15 / 255f, 24 / 255f, .82f), Edge = new(1, 1, 1, .13f), White = new("f4f7fb"), Muted = new("91a4b8"), Cyan = new("64e4e8"), Gold = new("f5c56b"), Soft = new("c7d2df");
    readonly Dictionary<string, Action<string>> texts = []; readonly Dictionary<string, Action<bool>> seen = [], lit = []; readonly Dictionary<string, Action<JsonElement>> shapes = []; readonly Dictionary<int, (Texture2D t, SubViewport v)> pictures = [];
    public Action<string> Do;   // what the game asks of the window: full screen, the testers' lines
    public Canvas Radar, Over; Control page, gps; MapPage map; MenuBox menu; TitleCard title; PauseCard pause; PanelContainer toast; Label big; ColorRect fill; float toastK, bigK; bool toastOn, bigOn; Marks marks; readonly GameThread game;

    internal static StyleBoxFlat Box(Color c, int r = 13, int px = 0, int py = 0, bool edge = true) { var b = new StyleBoxFlat { BgColor = c, BorderColor = Edge, ContentMarginLeft = px, ContentMarginRight = px, ContentMarginTop = py, ContentMarginBottom = py, AntiAliasing = true }; b.SetCornerRadiusAll(r); if (edge) b.SetBorderWidthAll(1); return b; }
    internal static Label Text(string t, int size, int weight, Color c, float space = 0)
    {
        var l = new Label { Text = t, MouseFilter = MouseFilterEnum.Ignore, VerticalAlignment = VerticalAlignment.Center }; Font f = Canvas.Weight(weight); if (space != 0) f = new FontVariation { BaseFont = ((FontVariation)f).BaseFont, VariationOpentype = ((FontVariation)f).VariationOpentype, SpacingGlyph = (int)MathF.Round(size * space) };
        l.AddThemeFontOverride("font", f); l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", c); return l;
    }
    static RichTextLabel Rich(int size, int weight, Color c)
    {
        var r = new RichTextLabel { BbcodeEnabled = true, FitContent = true, AutowrapMode = TextServer.AutowrapMode.Off, ScrollActive = false, MouseFilter = MouseFilterEnum.Ignore };
        r.AddThemeFontOverride("normal_font", Canvas.Weight(weight)); r.AddThemeFontOverride("bold_font", Canvas.Weight(800)); foreach (var k in new[] { "normal_font_size", "bold_font_size" }) r.AddThemeFontSizeOverride(k, size); r.AddThemeColorOverride("default_color", c); return r;
    }
    internal static T Row<T>(Control into, params Control[] kids) where T : BoxContainer, new() { var b = new T { MouseFilter = MouseFilterEnum.Ignore }; foreach (var k in kids) b.AddChild(k); into.AddChild(b); return b; }
    internal static Control Wide(Control c) { c.SizeFlagsHorizontal = SizeFlags.ExpandFill; return c; }
    internal static Control Cut(Label l) { l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.SizeFlagsHorizontal = SizeFlags.ExpandFill; return l; }
    PanelContainer Panel(Control into, float ax, float ay, Vector2 at, float width, int px, int py)
    {   // ax, ay: which corner of the picture it keeps to; at: how far from there
        var p = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(width, 0), AnchorLeft = ax, AnchorRight = ax, AnchorTop = ay, AnchorBottom = ay, OffsetLeft = at.X, OffsetRight = at.X, OffsetTop = at.Y, OffsetBottom = at.Y, GrowHorizontal = ax == 0 ? GrowDirection.End : ax == 1 ? GrowDirection.Begin : GrowDirection.Both, GrowVertical = ay == 0 ? GrowDirection.End : GrowDirection.Begin };
        p.AddThemeStyleboxOverride("panel", Box(Pane, 13, px, py)); into.AddChild(p); return p;
    }
    internal Label Named(string id, Label l) { texts[id] = s => l.Text = s; return l; }

    public Hud(GameThread game)
    {
        this.game = game; MouseFilter = MouseFilterEnum.Ignore; SetAnchorsPreset(LayoutPreset.FullRect);
        Over = new Canvas { MouseFilter = MouseFilterEnum.Ignore, Picture = Picture }; Over.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(Over); marks = new Marks(); marks.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(marks);
        page = new Control { MouseFilter = MouseFilterEnum.Ignore }; page.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(page); static void Gap(BoxContainer b, int g) => b.AddThemeConstantOverride("separation", g);
        {   // place, clock, weather, cash
            var v = Row<VBoxContainer>(Panel(page, 0, 0, new(18, 18), 260, 15, 12)); Gap(v, 6); var mark = new PanelContainer { CustomMinimumSize = new(25, 25) }; mark.AddThemeStyleboxOverride("panel", Box(new Color("47b1c5"), 8, 0, 0, false)); var d = Text("◆", 13, 900, new Color("06141a")); d.HorizontalAlignment = HorizontalAlignment.Center; mark.AddChild(d);
            Gap(Row<HBoxContainer>(v, mark, Text("PORT MERIDIAN", 13, 850, White, .12f)), 9); var town = new MarginContainer(); town.AddThemeConstantOverride("margin_left", 34); town.AddChild(Named("townName", Text("", 9, 500, new Color("8da0b6"), .16f))); v.AddChild(town);
            var rule = new ColorRect { Color = Edge, CustomMinimumSize = new(0, 1), MouseFilter = MouseFilterEnum.Ignore }; v.AddChild(rule); Gap(Row<HBoxContainer>(v, Wide(Named("districtName", Text("", 11, 500, Soft))), Named("weatherTag", Text("", 11, 500, new Color("9fb3c4"))), Named("clock", Text("", 11, 700, Cyan))), 12); Gap(Row<HBoxContainer>(v, Wide(Text("CASH", 11, 500, Soft)), Named("cash", Text("", 11, 800, Gold))), 12);
        }
        {   // the radar
            var v = Row<VBoxContainer>(Panel(page, 1, 0, new(-18, 18), 204, 9, 9)); Gap(v, 6); Gap(Row<HBoxContainer>(v, Text("RADAR", 9, 800, new Color("a7b8ca"), .14f), Cut(Named("mapDistrict", Text("", 9, 800, new Color("a7b8ca"), .1f)))), 8); ((Label)v.GetChild(0).GetChild(1)).HorizontalAlignment = HorizontalAlignment.Right;
            var hole = new Control { CustomMinimumSize = new(184, 145), ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }; Radar = new Canvas { Per = 2, Picture = Picture, MouseFilter = MouseFilterEnum.Ignore }; Radar.SetAnchorsPreset(LayoutPreset.FullRect); hole.AddChild(Radar); v.AddChild(hole); Row<HBoxContainer>(v, Wide(Named("mapSeed", Text("", 9, 500, new Color("899bad")))), Named("mapCoords", Text("", 9, 500, new Color("899bad"))));
        }
        {   // what you are in, what E does, how fast
            var v = Row<VBoxContainer>(Panel(page, 1, 1, new(-18, -18), 280, 14, 12)); Gap(v, 9); var speed = Rich(28, 800, White); texts["speedReadout"] = s => speed.Text = s; var left = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; Gap(left, 1); var h = Row<HBoxContainer>(v, Wide(left), speed); left.AddChild(Cut(Named("vehName", Text("", 15, 800, White)))); var sub = Text("", 9, 600, Muted, .08f); left.AddChild(Cut(sub)); texts["vehSub"] = s => sub.Text = s.ToUpperInvariant();
            var bar = new Control { CustomMinimumSize = new(0, 4), ClipContents = true, MouseFilter = MouseFilterEnum.Ignore }; var back = new ColorRect { Color = new Color(1, 1, 1, .1f), MouseFilter = MouseFilterEnum.Ignore }; back.SetAnchorsPreset(LayoutPreset.FullRect); bar.AddChild(back); fill = new ColorRect { Color = new Color("6fcfb8"), AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore }; bar.AddChild(fill); v.AddChild(bar);
            v.AddChild(new ColorRect { Color = Edge, CustomMinimumSize = new(0, 1), MouseFilter = MouseFilterEnum.Ignore }); var icon = new PanelContainer { CustomMinimumSize = new(28, 28), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore }; icon.AddThemeStyleboxOverride("panel", Box(new(100 / 255f, 228 / 255f, 232 / 255f, .12f), 8, 0, 0, false)); var note = Text("♫", 14, 700, Cyan); note.HorizontalAlignment = HorizontalAlignment.Center; icon.AddChild(note);
            var radio = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; Gap(radio, 0); radio.AddChild(Cut(Named("stationName", Text("", 11, 800, White)))); radio.AddChild(Cut(Named("stationTrack", Text("", 9, 500, new Color("c1cfdb"))))); radio.AddChild(Cut(Named("stationGenre", Text("", 8, 500, new Color("8196aa"))))); Gap(Row<HBoxContainer>(v, icon, Wide(radio)), 8);
        }
        { var o = Rich(11, 500, new Color("ced9e5")); Panel(page, .5f, 0, new(0, 18), 0, 13, 8).AddChild(o); texts["objective"] = s => o.Text = s; }
        { var p = Panel(page, 1, 0, new(-18, 238), 204, 11, 7); gps = p; p.Visible = false; Gap(Row<HBoxContainer>(p, Text("GPS", 9, 900, Cyan, .14f), Named("gpsName", Text("", 11, 600, White)), Named("gpsDist", Text("", 11, 800, Gold))), 10); seen["gpsBar"] = on => p.Visible = on; }
        { var k = Text("E ENTER · J JOURNAL · C TOW\nQ PIN · T CLOCK\nV CAMERA · R RADIO · ESC MENU", 9, 500, new Color(.886f, .933f, .969f, .58f), .1f); k.HorizontalAlignment = HorizontalAlignment.Right; k.AnchorLeft = k.AnchorRight = k.AnchorTop = k.AnchorBottom = 1; k.OffsetLeft = k.OffsetRight = -18; k.OffsetTop = k.OffsetBottom = -176; k.GrowHorizontal = k.GrowVertical = GrowDirection.Begin; page.AddChild(k); texts["keys"] = s => { k.Text = s; map?.Pad(s.StartsWith("Y ")); pause?.Pad(s.StartsWith("Y ")); }; }
        map = new MapPage(this, game) { Visible = false }; AddChild(map); seen["bigMap"] = on => { map.Visible = on; Place(); };
        menu = new MenuBox(this, game); AddChild(menu); seen["actMenu"] = on => menu.Open = on;
        pause = new PauseCard(this, game); AddChild(pause); title = new TitleCard(this, game); AddChild(title);
        toast = Panel(this, .5f, 1, new(0, -28), 0, 14, 9); toast.AddThemeStyleboxOverride("panel", Box(new Color(8 / 255f, 14 / 255f, 22 / 255f, .9f), 9, 14, 9)); toast.AddChild(Named("toast", Text("", 11, 500, new Color("e7eff7")))); toast.Modulate = new Color(1, 1, 1, 0); seen["toast"] = on => toastOn = on;
        big = Text("", 56, 900, White); big.HorizontalAlignment = HorizontalAlignment.Center; big.AnchorLeft = 0; big.AnchorRight = 1; big.AnchorTop = big.AnchorBottom = .3f; big.GrowVertical = GrowDirection.Both; big.AddThemeConstantOverride("outline_size", 14); big.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, .35f)); big.Modulate = new Color(1, 1, 1, 0); AddChild(big); Named("bigText", big); seen["bigText"] = on => bigOn = on;
    }
    /// Another canvas laid on one of these (a tile of the map): drawn once into a picture of its own.
    internal Texture2D Picture(int id) => pictures.TryGetValue(id, out var p) ? p.t : null;
    void Develop(int id, Drawing d)
    {
        if (pictures.Remove(id, out var old)) old.v.QueueFree(); if (d == null) return;
        var v = new SubViewport { Size = new Vector2I(Math.Max(2, d.W), Math.Max(2, d.H)), Disable3D = true, TransparentBg = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Once, GuiDisableInput = true }; var c = new Canvas { What = d, Size = new Vector2(d.W, d.H), Picture = Picture }; v.AddChild(c); AddChild(v); pictures[id] = (v.GetTexture(), v);
    }
    /// Each frame: what the game has written since.
    public double Ms;   // what it takes, in the middle of the last while
    public void Show(float dt, Camera3D cam, double ox, double oy)
    {
        double t0 = GameThread.Now;
        while (game.Pictures.TryDequeue(out var p)) Develop(p.id, p.d); while (game.Written.TryDequeue(out var w)) { if (w.how == 0 && texts.TryGetValue(w.id, out var f)) f(w.what); else if (w.how == 1 && seen.TryGetValue(w.id, out var g)) g(w.what == "1"); else if (w.how == 5 && lit.TryGetValue(w.id, out var li)) li(w.what == "1"); else if (w.how == 4) Do?.Invoke(w.what); else if (w.how == 3) { if (w.id == "actMenuBody") menu.List(w.what); else if (shapes.TryGetValue(w.id, out var sh)) { using var doc = JsonDocument.Parse(w.what); sh(doc.RootElement); } else map.List(w.id, w.what); } else if (w.how == 2 && w.id == "speedMeter" && float.TryParse(w.what.TrimEnd('%'), out var pc)) fill.AnchorRight = pc / 100; }
        if (System.Threading.Interlocked.Exchange(ref game.RadarNew, null) is { } r) { Radar.What = r; Radar.QueueRedraw(); } if (System.Threading.Interlocked.Exchange(ref game.OverNew, null) is { } o) { bool any = o.N > 0 || Over.What is { N: > 0 }; Over.What = o; if (any) Over.QueueRedraw(); }
        if (System.Threading.Interlocked.Exchange(ref game.MapNew, null) is { } mp) map.Draw(mp);
        if (System.Threading.Interlocked.Exchange(ref game.MarksNew, null) is { } m) marks.What = m; marks.Turn(cam, ox, oy);
        if (title.Open != titled) { titled = title.Open; Place(); }
        float Go(float k, bool on) => Mathf.MoveToward(k, on ? 1 : 0, dt / .2f); menu.Fade(dt); title.Fade(dt); pause.Fade(dt); toastK = Go(toastK, toastOn); bigK = Go(bigK, bigOn); toast.Modulate = new Color(1, 1, 1, toastK); big.Modulate = new Color(1, 1, 1, bigK); big.PivotOffset = big.Size / 2; big.Scale = Vector2.One * (.92f + .08f * bigK); Ms += ((GameThread.Now - t0) * 1000 - Ms) * .05;
    }
    /// Is the HUD wanted (F1)? While the map is open that takes its place.
    bool shown = true, titled = true; public bool Shown { get => shown; set { shown = value; Place(); } } public bool MapOpen => map.Visible; public MapPage Map => map; public MenuBox Menu => menu; public bool Page => map.Visible || menu.Open || title.Open || pause.Open; public TitleCard Title => title; public PauseCard Pause => pause;
    public void Words(string id, Action<string> f) => texts[id] = f; public void Seen(string id, Action<bool> f) => seen[id] = f; public void Lit(string id, Action<bool> f) => lit[id] = f; public void Shape(string id, Action<JsonElement> f) => shapes[id] = f; public void Text(string id, string s) { if (texts.TryGetValue(id, out var f)) f(s); }
    void Place() { page.Visible = marks.Visible = Over.Visible = shown && !map.Visible && !title.Open; }
}

/// Marks that belong to a place in the world (where you are going, a workshop's name): put on the picture where the camera sees that place now, between two steps too.
public partial class Marks : Control
{
    public sealed class List { public double[] A = []; public string[] Words = []; } public List What; readonly List<(Vector2 at, float turn, string t, Color c, int kind, float a)> now = [];
    public void Turn(Camera3D cam, double ox, double oy)
    {
        int had = now.Count; now.Clear(); if (What != null) for (int i = 0; i + 6 < What.A.Length + 1 && i / 7 < What.Words.Length; i += 7)
            {   // x, y, z, kind, how much of it, colour twice
                var a = What.A; var p = new Vector3((float)((a[i] - ox) * .1), (float)(a[i + 2] * .1), (float)((a[i + 1] - oy) * .1)); var c = Color.Color8((byte)((int)a[i + 5] & 255), (byte)((int)a[i + 6] >> 8), (byte)((int)a[i + 6] & 255)); int kind = (int)a[i + 3]; bool behind = cam.IsPositionBehind(p); var at = behind ? default : cam.UnprojectPosition(p); var z = Size;
                if (kind == 0 && (behind || at.X < 30 || at.X > z.X - 30 || at.Y < 70 || at.Y > z.Y - 140)) { var l = cam.GlobalTransform.AffineInverse() * p; now.Add((new Vector2(z.X / 2, 116), MathF.Atan2(l.X, -l.Z), "", c, 2, 1)); }
                else if (!behind) now.Add((at, 0, What.Words[i / 7], c, kind, (float)a[i + 4]));
            }
        if (had + now.Count > 0) QueueRedraw();
    }
    public override void _Draw()
    {
        var f = Canvas.Weight(800); foreach (var (at, turn, t, c, kind, a) in now)
        {
            if (kind == 2) { DrawSetTransform(at, turn); DrawColoredPolygon([new(0, -16), new(10, 4), new(0, -1)], c); DrawColoredPolygon([new(0, -16), new(0, -1), new(-10, 4)], c); DrawSetTransform(Vector2.Zero); continue; }
            float w = f.GetStringSize(t, HorizontalAlignment.Left, -1, 10).X + 14; if (kind == 0) { DrawColoredPolygon([at + new Vector2(0, -9), at + new Vector2(8, 0), at + new Vector2(0, 9), at + new Vector2(-8, 0)], c); DrawRect(new Rect2(at.X - w / 2, at.Y + 13, w, 15), new Color(8 / 255f, 14 / 255f, 22 / 255f, .75f)); DrawString(f, at + new Vector2(-w / 2 + 7, 24), t, HorizontalAlignment.Left, -1, 10, c); }
            else { DrawRect(new Rect2(at.X - w / 2, at.Y - 11, w, 20), new Color(18 / 255f, 64 / 255f, 42 / 255f, .88f * a)); DrawString(f, at + new Vector2(-w / 2 + 7, 3), t, HorizontalAlignment.Left, -1, 10, new Color(c.R, c.G, c.B, a)); }
        }
    }
}
