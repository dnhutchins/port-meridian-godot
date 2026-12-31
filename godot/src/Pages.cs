using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.RegularExpressions;
using Godot;
namespace PortMeridian;

/// The title and the pause screen. The page's own code (game.js) decides what they say and what their buttons do; here they are drawn.
public partial class Cards : Control
{
    protected static readonly Color Cyan = new("64e4e8"), White = new("f4f7fb"), Soft = new("aebdcb"), Grey = new("91a4b8"), Faint = new("6f8295"), Gold = new("f5c56b"); protected readonly Hud hud; protected readonly GameThread game; protected readonly VBoxContainer rows; readonly PanelContainer card; protected readonly Dictionary<string, Button> knobs = [];
    float k; bool on;
    protected Cards(Hud hud, GameThread game, float width)
    {
        this.hud = hud; this.game = game; SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Stop; Visible = false; var g = new Gradient { Colors = [new(5 / 255f, 11 / 255f, 18 / 255f, .84f), new(8 / 255f, 17 / 255f, 26 / 255f, .69f)] }; var back = new TextureRect { Texture = new GradientTexture2D { Gradient = g, Width = 64, Height = 64, FillFrom = Vector2.Zero, FillTo = Vector2.One }, StretchMode = TextureRect.StretchModeEnum.Scale, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore }; back.SetAnchorsPreset(LayoutPreset.FullRect); AddChild(back);
        card = new PanelContainer { AnchorLeft = .5f, AnchorRight = .5f, AnchorTop = .5f, AnchorBottom = .5f, GrowHorizontal = GrowDirection.Both, GrowVertical = GrowDirection.Both, CustomMinimumSize = new(width, 0) }; var b = Hud.Box(new Color(11 / 255f, 20 / 255f, 30 / 255f, .96f), 18, 28, 22); b.BorderColor = new(1, 1, 1, .18f); b.ShadowColor = new(0, 0, 0, .4f); b.ShadowSize = 30; card.AddThemeStyleboxOverride("panel", b); AddChild(card); rows = Hud.Row<VBoxContainer>(card); rows.AddThemeConstantOverride("separation", 9);
    }
    public bool Open { get => on; set { on = value; if (on) Visible = true; MouseFilter = on ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore; } }
    public void Fade(float dt) { if (k == (on ? 1 : 0)) return; k = Mathf.MoveToward(k, on ? 1 : 0, dt / .3f); Modulate = new(1, 1, 1, k); Visible = k > 0; }
    protected void Say(string id, Label l) => hud.Named(id, l);
    /// A big line without the air above and below it that its type asks for.
    protected static Label Tight(Label l, int high) { l.ClipText = false; l.AddThemeConstantOverride("line_spacing", 0); l.AddThemeFontOverride("font", new FontVariation { BaseFont = ((FontVariation)l.GetThemeFont("font")).BaseFont, VariationOpentype = ((FontVariation)l.GetThemeFont("font")).VariationOpentype, SpacingGlyph = ((FontVariation)l.GetThemeFont("font")).SpacingGlyph, SpacingTop = (high - (int)l.GetThemeFont("font").GetHeight(l.GetThemeFontSize("font_size"))) / 2, SpacingBottom = (high - (int)l.GetThemeFont("font").GetHeight(l.GetThemeFontSize("font_size"))) / 2 }); return l; }
    protected static T Gap<T>(T b, int g) where T : BoxContainer { b.AddThemeConstantOverride("separation", g); return b; }
    /// A button of the page: pressed, the game hears of it by its id; its words and whether it is there come from there too.
    protected Button Knob(string id, string text, bool main = false, int size = 10)
    {
        var b = knobs[id] = new Button { Text = text, FocusMode = FocusModeEnum.None, ActionMode = BaseButton.ActionModeEnum.Press, MouseDefaultCursorShape = CursorShape.PointingHand }; b.AddThemeFontOverride("font", Canvas.Weight(main ? 900 : 800)); b.AddThemeFontSizeOverride("font_size", size); var ink = main ? new Color("061a20") : new Color("eff6fb"); foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(c, ink); b.AddThemeColorOverride("font_disabled_color", ink with { A = .5f });
        Look(b, main, false); b.Pressed += () => game.Asks.Enqueue(a => a.press(id, -1)); hud.Words(id, s => b.Text = Plain(s)); hud.Seen(id, on => b.Visible = on); hud.Lit(id, on => Look(b, main, on)); return b;
    }
    static void Look(Button b, bool main, bool lit)
    {
        var back = main ? new Color("5ccdd6") : new Color(1, 1, 1, .08f); foreach (var (n, c) in new[] { ("normal", back), ("hover", main ? new Color("7ce6ea") : new Color(1, 1, 1, .16f)), ("pressed", back), ("disabled", back with { A = back.A * .5f }) }) { var s = Hud.Box(c, 9, main ? 18 : 12, main ? 11 : 8); if (lit) { s.BorderColor = Gold; s.SetBorderWidthAll(2); } b.AddThemeStyleboxOverride(n, s); }
    }
    protected static string Plain(string s) => Regex.Replace(s.Replace("[font_size=9]", "\n"), @"\[/?[a-z_]+[^\]]*\]", "").Trim();
    public string Knobs() => string.Join(" ", knobs.Keys); public Vector2? Where(string id) => knobs.TryGetValue(id, out var b) && b.IsVisibleInTree() ? b.GetGlobalRect().GetCenter() : null;
}

public partial class TitleCard : Cards
{
    readonly LineEdit seed; readonly Label wait; bool ready;
    public TitleCard(Hud hud, GameThread game) : base(hud, game, 600)
    {
        var top = Gap(Hud.Row<HBoxContainer>(rows), 10); var kicker = Hud.Text("OPEN CITY", 10, 800, Cyan, .24f); top.AddChild(kicker); Say("introKicker", kicker); var v = Hud.Text("", 9, 500, Faint, .08f); top.AddChild(v); hud.Words("versionTag", s => v.Text = $"{Edition} · city {s}"); rows.AddChild(Tight(Hud.Text("PORT MERIDIAN", 46, 900, White, -.05f), 48));
        var text = Hud.Text("", 12, 500, Soft); text.AutowrapMode = TextServer.AutowrapMode.WordSmart; text.CustomMinimumSize = new(540, 0); rows.AddChild(text); Say("introText", text); var f = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore }; f.AddThemeConstantOverride("h_separation", 8); f.AddThemeConstantOverride("v_separation", 8); rows.AddChild(f);
        hud.Shape("introFeatures", json => { MapPage.Empty(f); foreach (var q in json.EnumerateArray()) if (q.ValueKind == JsonValueKind.Array) { var p = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill }; p.AddThemeStyleboxOverride("panel", Hud.Box(new(1, 1, 1, .035f), 9, 10, 7)); var c = Gap(Hud.Row<VBoxContainer>(p), 2); int i = 0; foreach (var w in q.EnumerateArray()) if (i++ > 3) { bool head = w.ValueKind == JsonValueKind.Array; var l = Hud.Text((head ? MapPage.Words(w) : w.GetString()).Trim(), head ? 11 : 10, head ? 800 : 500, head ? White : new Color("c7d3df")); if (!head) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new(245, 0); } if (l.Text != "") c.AddChild(l); } f.AddChild(p); } });
        seed = new LineEdit { MaxLength = 40, SizeFlagsHorizontal = SizeFlags.ExpandFill, ContextMenuEnabled = false, CaretBlink = true }; seed.AddThemeFontOverride("font", Canvas.Weight(700)); seed.AddThemeFontSizeOverride("font_size", 12); seed.AddThemeStyleboxOverride("normal", Hud.Box(new(1, 1, 1, .06f), 8, 10, 7)); var fo = Hud.Box(new(1, 1, 1, .06f), 8, 10, 7); fo.BorderColor = Cyan with { A = .5f }; fo.SetBorderWidthAll(2); seed.AddThemeStyleboxOverride("focus", fo); hud.Words("seedInput", s => { if (!seed.HasFocus()) seed.Text = s; was = s; });
        seed.TextSubmitted += s => { seed.ReleaseFocus(); was = s; game.Asks.Enqueue(a => a.seed(s, true)); }; seed.FocusExited += () => { var s = seed.Text.Trim(); if (s != was && s != "") { was = s; game.Asks.Enqueue(a => a.seed(s, false)); } };
        var daily = Knob("seedDaily", "📅 DAILY"); var mark = Hud.Text("●", 10, 800, new Color("6be38f")); mark.Visible = false; hud.Seen("dailyBadge", on => mark.Visible = on); Gap(Hud.Row<HBoxContainer>(rows, Hud.Text("CITY SEED", 9, 800, Grey, .18f), seed, Knob("seedRandom", "🎲"), daily, mark), 8);
        var note = new PanelContainer { Visible = false }; note.AddThemeStyleboxOverride("panel", Hud.Box(new(100 / 255f, 228 / 255f, 232 / 255f, .05f), 10, 12, 9)); rows.AddChild(note); hud.Seen("saveNote", on => note.Visible = on); var n = Gap(Hud.Row<VBoxContainer>(note), 6); var head2 = Hud.Text("", 10, 800, Cyan, .12f); n.AddChild(head2); Say("saveNoteHead", head2); var body = Hud.Text("", 11, 500, Soft); body.AutowrapMode = TextServer.AutowrapMode.WordSmart; body.CustomMinimumSize = new(510, 0); n.AddChild(body); Say("saveNoteText", body); Gap(Hud.Row<HBoxContainer>(n, Knob("saveNoteYes", "RESTORE"), Knob("saveNoteNo", "OK")), 6);
        var go = Knob("startButton", "PLAY  →", true, 12); go.SizeFlagsHorizontal = SizeFlags.ExpandFill; go.CustomMinimumSize = new(0, 44); var other = Knob("altButton", "NEW CITY"); other.Visible = false; Gap(Hud.Row<HBoxContainer>(rows, go, other), 8); foreach (var b in knobs.Values) b.Disabled = true; wait = Hud.Text("", 10, 700, Gold, .12f); wait.HorizontalAlignment = HorizontalAlignment.Center; rows.AddChild(wait);
        var foot = Hud.Text("WASD DRIVE · MOUSE LOOK · E ENTER · J JOURNAL · N MAP · C TOW · Q PIN · V CAMERA · ESC MENU\nCONTROLLER: Menu starts · X random city · Y today's city · the full layout is on the pause screen", 9, 500, Faint, .03f); rows.AddChild(foot); Gap(Hud.Row<HBoxContainer>(rows, Knob("gBring", "SAVES FROM THE BROWSER", false, 9), Hud.Wide(new Control { MouseFilter = MouseFilterEnum.Ignore }), Knob("gLeave", "QUIT", false, 9)), 8);
        hud.Seen("startOverlay", on => { Open = on; if (!on) seed.ReleaseFocus(); });
    }
    public string Edition = ""; string was = ""; public bool Typing => seed.HasFocus(); public string Seed => seed.Text; public Vector2 SeedAt => seed.GetGlobalRect().GetCenter(); public void All() => seed.SelectAll();
    /// Nothing can be pressed while a city is being built; quitting always can.
    public void Busy(string what) { bool now = what == ""; if (wait.Text != what) wait.Text = what; if (now == ready) return; ready = now; foreach (var (id, b) in knobs) b.Disabled = !now && id != "gLeave"; seed.Editable = now; }
}

public partial class PauseCard : Cards
{
    readonly Label keys;
    public PauseCard(Hud hud, GameThread game) : base(hud, game, 690)
    {
        var a = Hud.Text("PORT MERIDIAN", 10, 800, Cyan, .24f); var h = Hud.Text("PAUSED", 28, 900, White, -.03f); var note = Hud.Text("The city can wait.", 11, 500, new Color("9babbc")); Tight(h, 32); foreach (var l in new[] { a, h, note }) { l.HorizontalAlignment = HorizontalAlignment.Center; rows.AddChild(l); } Say("pauseNote", note);
        var seed = Hud.Text("", 12, 800, Cyan); Say("pauseSeed", seed); var cash = Hud.Text("", 12, 800, Gold); Say("statCash", cash); Gap(Middle(Hud.Text("CITY SEED", 9, 700, Grey, .16f), seed, Hud.Text("·  CASH", 9, 700, Grey, .16f), cash), 8);
        var stats = Gap(Middle(), 26); hud.Shape("pauseStats", json => { MapPage.Empty(stats); foreach (var q in json.EnumerateArray()) if (q.ValueKind == JsonValueKind.Array) { var one = Gap(Hud.Row<VBoxContainer>(stats), 0); foreach (var (t, s, w, c) in new[] { (q[4].GetString(), 9, 600, new Color("9babbc")), (MapPage.Words(q[5]), 15, 800, White) }) { var l = Hud.Text(t, s, w, c, s < 10 ? .1f : 0); l.HorizontalAlignment = HorizontalAlignment.Center; one.AddChild(l); } } });
        Gap(Middle(Knob("resumeButton", "BACK TO THE CITY", true), Knob("mapButton", "MAP"), Knob("gCopy", "COPY SEED"), Knob("newCity", "NEW CITY…"), Knob("gTitle", "TITLE"), Knob("gQuit", "QUIT")), 8);
        var grid = new GridContainer { Columns = 2, MouseFilter = MouseFilterEnum.Ignore }; grid.AddThemeConstantOverride("h_separation", 24); grid.AddThemeConstantOverride("v_separation", 5); rows.AddChild(grid);
        foreach (var (name, value, id) in new[] { ("QUALITY", "qualityName", "gQuality"), ("VIEW DISTANCE", "viewName", "viewToggle"), ("WEATHER", "weatherName", "weatherToggle"), ("CITY DENSITY", "densityName", "gDensity"), ("FULL SCREEN", "fullName", "gFull"), ("HELD TO THE SCREEN'S RATE", "syncName", "gSync"), ("MOUSE SPEED", "mouseName", "gMouse"), ("HUD", "hudName", "gHud"), ("SIZE OF HUD AND MENUS", "sizeName", "gSize"), ("VOLUME: ALL", "allName", "gAll"), ("EFFECTS", "effectsName", "gEffects"), ("RADIO", "radioName", "gRadio") })
        { var v = Hud.Text("", 10, 800, new Color("eef6fb"), .06f); Say(value, v); var row = Gap(Hud.Row<HBoxContainer>(grid, Hud.Text(name, 9, 700, new Color("8196a8"), .1f), v, Hud.Wide(new Control { MouseFilter = MouseFilterEnum.Ignore }), Knob(id, "CHANGE", false, 9)), 8); row.SizeFlagsHorizontal = SizeFlags.ExpandFill; row.CustomMinimumSize = new(305, 0); }
        keys = Hud.Text("", 10, 500, new Color("a9b9c8")); rows.AddChild(keys); Pad(false); hud.Seen("pauseOverlay", on => Open = on);
    }
    HBoxContainer Middle(params Control[] c) { var b = Hud.Row<HBoxContainer>(rows, c); b.Alignment = BoxContainer.AlignmentMode.Center; return b; }
    public void Pad(bool on) => keys.Text = on
        ? "On foot: LS walk · RS look · hold A run · Y enter, use, talk · RB map pin\nCar: RT/LT gas and brake · RB handbrake · X brake · L3 horn · hold R3 look behind · Y get out\nPlane: RT/LT throttle · LS turn, pull back to climb · LB/RB turn · B air brake · hold Y bail out\nHelicopter: RT/LT climb and descend · LS fly and turn · LB/RB turn\nD-pad ▲ journal (LB/RB for QUICK) · ◀ ▶ radio · View camera · Menu pause\nPanels: D-pad or LS move · A pick · B back · map: RT/LT zoom · A route · Y clear"
        : "WASD drive, walk · SHIFT run, brake · SPACE handbrake, climb · X descend · W/S throttle in planes · hold E bail out\nE enter, use · J journal · N map · Q map pin · C tow · H horn · T skip hour · V camera · R, 1-3 radio · M mute\nF or F11 full screen · F1 HUD · F5 quality · F3 frame times";
}
