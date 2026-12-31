using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
namespace PortMeridian;

/// The map (N or Tab): what big-map.js draws, the places at its side, and the mouse, which goes back to it. Everything is worked out there.
public partial class MapPage : Control
{
    readonly GameThread game; readonly Canvas canvas; readonly PlaceList list; readonly HFlowContainer kinds; readonly PanelContainer chosen; readonly Label keys; bool drag, pad; Vector2 told;
    static readonly Color Grey = new("8fa1ae"), Pale = new("cfd9e0"), Ink = new("0b141c"), Route = new(70 / 255f, 210 / 255f, 1, .14f);

    public MapPage(Hud hud, GameThread game)
    {
        this.game = game; SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Stop; var back = new ColorRect { Color = new Color("24302c"), MouseFilter = MouseFilterEnum.Ignore }; back.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(back);
        canvas = new Canvas { MouseFilter = MouseFilterEnum.Stop, Picture = hud.Picture, ClipContents = true }; canvas.SetAnchorsPreset(LayoutPreset.FullRect); canvas.GuiInput += Mouse; AddChild(canvas); canvas.Resized += Tell;
        var head = Panel(9, 13); head.AnchorRight = 1; head.OffsetLeft = head.OffsetTop = 14; head.OffsetRight = -330; keys = Hud.Text("", 10, 700, Grey, .06f); keys.HorizontalAlignment = HorizontalAlignment.Right; Hud.Cut(keys);
        Hud.Row<HBoxContainer>(head, Hud.Text("MAP", 10, 800, new Color("64e4e8"), .24f), hud.Named("bmPlace", Hud.Text("", 10, 800, Pale, .12f)), keys, Press("×", "bmClose", -1, 14, new Color(1, 1, 1, .07f), Pale)).AddThemeConstantOverride("separation", 14);
        var side = Panel(11, 11); side.AnchorLeft = side.AnchorRight = side.AnchorBottom = 1; side.OffsetLeft = -314; side.OffsetRight = side.OffsetBottom = -14; side.OffsetTop = 14; kinds = new HFlowContainer(); kinds.AddThemeConstantOverride("h_separation", 5); kinds.AddThemeConstantOverride("v_separation", 5);
        chosen = new PanelContainer { Visible = false }; chosen.AddThemeStyleboxOverride("panel", Hud.Box(new Color(0, 0, 0, 0), 9, 9, 9)); list = new PlaceList(n => game.Asks.Enqueue(a => a.press("bmList", n))) { SizeFlagsVertical = SizeFlags.ExpandFill, ClipContents = true }; Hud.Row<VBoxContainer>(side, kinds, chosen, list).AddThemeConstantOverride("separation", 10);
        var zoom = new VBoxContainer { AnchorTop = 1, AnchorBottom = 1, OffsetLeft = 14, OffsetTop = -14, OffsetBottom = -14, GrowVertical = GrowDirection.Begin }; zoom.AddThemeConstantOverride("separation", 6); AddChild(zoom); foreach (var (t, id) in new[] { ("+", "bmIn"), ("−", "bmOut"), ("◎", "bmMe") }) { var b = Press(t, id, -1, 17, new Color(20 / 255f, 38 / 255f, 48 / 255f, .9f), new Color("dff6ff")); b.CustomMinimumSize = new(38, 38); zoom.AddChild(b); }
        Pad(false); VisibilityChanged += () => { drag = false; if (Visible) Tell(); };
    }
    PanelContainer Panel(int py, int px) { var p = new PanelContainer { MouseFilter = MouseFilterEnum.Stop }; p.AddThemeStyleboxOverride("panel", Hud.Box(Hud.Pane, 13, px, py)); AddChild(p); return p; }
    Button Press(string text, string id, int n, int size, Color back, Color front)
    {
        var b = new Button { Text = text, FocusMode = FocusModeEnum.None, ActionMode = BaseButton.ActionModeEnum.Press, MouseDefaultCursorShape = CursorShape.PointingHand }; b.AddThemeFontOverride("font", Canvas.Weight(800)); b.AddThemeFontSizeOverride("font_size", size); foreach (var k in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(k, front);
        b.AddThemeStyleboxOverride("normal", Hud.Box(back, 7, 8, 5)); foreach (var k in new[] { "hover", "pressed" }) b.AddThemeStyleboxOverride(k, Hud.Box(back.Lerp(Colors.White, .15f) with { A = Math.Max(back.A, .16f) }, 7, 8, 5)); b.Pressed += () => game.Asks.Enqueue(a => a.press(id, n)); return b;
    }
    public void Pad(bool on) { pad = on; keys.Text = on ? "LS PAN · RT/LT ZOOM · A ROUTE TO THE CROSSHAIR · ▲▼ THE LIST · Y CLEAR · B CLOSE" : "DRAG PAN · WHEEL ZOOM · CLICK A PLACE · DOUBLE-CLICK ROUTE · RIGHT-CLICK DROP A PIN · N / TAB / ESC CLOSE"; }
    void Tell() { var s = canvas.Size; if (s == told || s.X < 2) return; told = s; game.Asks.Enqueue(a => a.box("bigMapCanvas", s.X, s.Y)); }
    // for the check, which works the mouse (Main.MapUsed)
    public Vector2 Row(int i) => list.GetGlobalRect().Position + new Vector2(60, 15 + 30 * i); public Vector2? Knob(string text) { Vector2? Find(Node n) { if (n is Button b && b.Text == text) return b.GetGlobalRect().GetCenter(); foreach (var c in n.GetChildren()) if (Find(c) is { } p) return p; return null; } return Find(this); }
    public string Took() { var l = new List<double>(canvas.Times); canvas.Times.Clear(); if (l.Count == 0) return "not drawn"; l.Sort(); return $"drawn {l.Count} times, {l[l.Count / 2]:F1} ms in the middle, {l[^1]:F1} at most"; }
    public void Draw(Drawing d) { canvas.What = d; canvas.QueueRedraw(); }

    void Mouse(InputEvent e)
    {
        void Say(string type, Vector2 p, int button = 0, double delta = 0) => game.Asks.Enqueue(a => a.mouse("bigMapCanvas", type, p.X, p.Y, button, delta));
        if (e is InputEventMouseMotion m) { if (drag) Say("mousemove", m.Position); return; } if (e is not InputEventMouseButton b) return; var at = b.Position;
        switch (b.ButtonIndex)
        {
            case MouseButton.WheelUp when b.Pressed: Say("wheel", at, 0, -100 * Math.Max(1, b.Factor)); break; case MouseButton.WheelDown when b.Pressed: Say("wheel", at, 0, 100 * Math.Max(1, b.Factor)); break; case MouseButton.Right when b.Pressed: Say("contextmenu", at, 2); break;
            case MouseButton.Left: if (b.Pressed) { drag = true; Say("mousedown", at); } else if (drag) { drag = false; Say("mouseup", at); } if (b.DoubleClick) Say("dblclick", at); break;
        }
    }

    // ---- the lists (page.js, shape): [number, tag, classes, colour, what is in it...]
    internal static string Words(JsonElement q) { if (q.ValueKind == JsonValueKind.String) return q.GetString(); string s = ""; int i = 0; foreach (var k in q.EnumerateArray()) if (i++ > 3) s += Words(k); return s; }
    internal static Color Of(JsonElement q) => q[3].GetString() is { Length: > 3 } c ? new Color(c) : Grey;
    public void List(string id, string json)
    {
        using var doc = JsonDocument.Parse(json); var root = doc.RootElement;
        if (id == "bmCats") { Empty(kinds); foreach (var q in root.EnumerateArray()) { bool on = q[2].GetString() == "on"; kinds.AddChild(Press(Words(q), id, q[0].GetInt32(), 9, on ? Of(q) : new Color(1, 1, 1, .04f), on ? Ink : Grey)); } }
        else if (id == "bmSel")
        {
            Empty(chosen); chosen.Visible = root.GetArrayLength() > 0; if (!chosen.Visible) return; var v = Hud.Row<VBoxContainer>(chosen); v.AddThemeConstantOverride("separation", 5);
            foreach (var q in root.EnumerateArray()) switch (q[1].GetString()) { case "b": v.AddChild(Hud.Cut(Hud.Text(Words(q), 13, 800, new Color("dfe7ee")))); break; case "small": v.AddChild(Hud.Text(Words(q), 10, 600, Grey, .06f)); break; default: { var row = Hud.Row<HBoxContainer>(v); row.AddThemeConstantOverride("separation", 6); int i = 0; foreach (var b in q.EnumerateArray()) if (i++ > 3) { bool alt = b[2].GetString() == "alt"; row.AddChild(Press(Words(b), id, b[0].GetInt32(), 10, alt ? new Color(1, 1, 1, .05f) : Route, alt ? new Color("b7c4cd") : new Color("dff6ff"))); } break; } }
        }
        else if (id == "bmList")
        {
            var rows = new List<PlaceList.Row>(); foreach (var q in root.EnumerateArray()) if (q.GetArrayLength() > 6) rows.Add(new(q[0].GetInt32(), Words(q[4]), Of(q[4]), Words(q[5]), Words(q[6]), q[2].GetString() == "sel")); list.Show(rows);
        }
    }
    internal static void Empty(Node n) { foreach (var c in n.GetChildren()) { n.RemoveChild(c); c.QueueFree(); } }
}

/// The places near by, a line for each; drawn by itself, as it is new every two seconds.
public partial class PlaceList(Action<int> press) : Control
{
    public readonly record struct Row(int N, string Icon, Color Col, string Name, string Far, bool Sel); List<Row> rows = []; float at; int over = -1, sel = -1; const float High = 30;
    public void Show(List<Row> r) { rows = r; int s = r.FindIndex(q => q.Sel); if (s >= 0 && s != sel) at = Math.Clamp(at, (s + 1) * High - Size.Y, s * High); sel = s; Move(0); }
    void Move(float by) { at = Math.Clamp(at + by, 0, Math.Max(0, rows.Count * High - Size.Y)); QueueRedraw(); }
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion m) { int o = (int)((m.Position.Y + at) / High); if (o != over) { over = o; QueueRedraw(); } }
        else if (e is InputEventMouseButton { Pressed: true } b) { if (b.ButtonIndex == MouseButton.WheelUp) Move(-60 * Math.Max(1, b.Factor)); else if (b.ButtonIndex == MouseButton.WheelDown) Move(60 * Math.Max(1, b.Factor)); else if (b.ButtonIndex == MouseButton.Left) { int i = (int)((b.Position.Y + at) / High); if (i >= 0 && i < rows.Count) press(rows[i].N); } AcceptEvent(); }
    }
    public override void _Notification(int what) { if (what == NotificationMouseExit) { over = -1; QueueRedraw(); } else if (what == NotificationResized) Move(0); }
    public override void _Draw()
    {
        var name = Canvas.Weight(500); var bold = Canvas.Weight(900); var pale = new Color("cfd9e0"); var grey = new Color("8fa1ae"); if (rows.Count == 0) { DrawMultilineString(name, new(7, 20), "Nothing of these kinds nearby yet: places fill in as the city is built round you.", HorizontalAlignment.Left, Size.X - 14, 11, -1, pale); return; }
        for (int i = Math.Max(0, (int)(at / High)); i < rows.Count && i * High - at < Size.Y; i++)
        {
            var r = rows[i]; float y = i * High - at, wide = name.GetStringSize(r.Far, HorizontalAlignment.Left, -1, 10).X; if (r.Sel || i == over) DrawStyleBox(back, new Rect2(0, y, Size.X - 6, High - 2)); DrawCircle(new(16, y + 14), 9, r.Col, true, -1, true); float w = bold.GetStringSize(r.Icon, HorizontalAlignment.Left, -1, 10).X; DrawString(bold, new(16 - w / 2, y + 17.6f), r.Icon, HorizontalAlignment.Left, -1, 10, new Color("0b141c"));
            DrawString(name, new(33, y + 18), r.Name, HorizontalAlignment.Left, Size.X - 33 - wide - 20, 11, pale); DrawString(name, new(Size.X - 12 - wide, y + 18), r.Far, HorizontalAlignment.Left, -1, 10, grey);
        }
        float all = rows.Count * High; if (all > Size.Y) DrawRect(new Rect2(Size.X - 3, at / all * Size.Y, 3, Size.Y * Size.Y / all), new Color(1, 1, 1, .18f));
    }
    static readonly StyleBoxFlat back = Hud.Box(new Color(1, 1, 1, .07f), 7, 0, 0, false);
}
