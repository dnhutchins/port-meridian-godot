using System;
using System.Text.Json;
using Godot;
namespace PortMeridian;

/// The journal (J): the garage, the quick page and the departures of a station. journal.js writes its lines and hears the keys; here they are shown, and pressed.
public partial class MenuBox : PanelContainer
{
    static readonly Color Pale = new("eef6fb"), Grey = new("93a6b8"), Gold = new("f5c56b"), CyanTint = new(100 / 255f, 228 / 255f, 232 / 255f); readonly GameThread game; readonly VBoxContainer rows; float k; bool on;
    public MenuBox(Hud hud, GameThread game)
    {
        this.game = game; AnchorLeft = AnchorRight = AnchorTop = AnchorBottom = .5f; GrowHorizontal = GrowVertical = GrowDirection.Both; CustomMinimumSize = new(430, 0); MouseFilter = MouseFilterEnum.Stop; Visible = false; AddThemeStyleboxOverride("panel", Hud.Box(Hud.Pane with { A = .92f }, 13, 14, 14));
        var close = new Button { Text = "×", FocusMode = FocusModeEnum.None, CustomMinimumSize = new(24, 25) }; close.AddThemeFontOverride("font", Canvas.Weight(700)); close.AddThemeFontSizeOverride("font_size", 13); close.AddThemeStyleboxOverride("normal", Hud.Box(new(1, 1, 1, .07f), 7)); close.AddThemeStyleboxOverride("hover", Hud.Box(new(1, 1, 1, .15f), 7)); close.AddThemeStyleboxOverride("pressed", Hud.Box(new(1, 1, 1, .15f), 7)); close.Pressed += () => game.Asks.Enqueue(a => a.press("actMenuClose", -1));
        var v = Hud.Row<VBoxContainer>(this); v.AddThemeConstantOverride("separation", 10); Hud.Row<HBoxContainer>(v, Hud.Wide(hud.Named("actMenuTitle", Hud.Text("JOURNAL", 10, 900, new Color("64e4e8"), .22f))), close); rows = Hud.Row<VBoxContainer>(v); rows.AddThemeConstantOverride("separation", 6);
        var foot = Hud.Text("NUMBER KEYS OR CLICK · J / ESC TO CLOSE", 9, 500, new Color("6f8295"), .08f); foot.HorizontalAlignment = HorizontalAlignment.Center; v.AddChild(foot);
    }
    public bool Open { get => on; set { on = value; if (value) Visible = true; MouseFilter = value ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore; } }
    public void Fade(float dt) { if (k == (on ? 1 : 0)) return; k = Mathf.MoveToward(k, on ? 1 : 0, dt / .15f); Modulate = new Color(1, 1, 1, k); Visible = k > 0; }
    public void List(string json)
    {
        using var doc = JsonDocument.Parse(json); MapPage.Empty(rows);
        foreach (var q in doc.RootElement.EnumerateArray())
        {
            string cls = q[2].GetString(); bool off = cls.Contains(" off"), sel = cls.Contains(" sel"); int n = q[0].GetInt32(); var kbd = new PanelContainer { CustomMinimumSize = new(30, 20), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore }; kbd.AddThemeStyleboxOverride("panel", Hud.Box(new(1, 1, 1, .07f), 5, 5, 1)); var key = Hud.Text(MapPage.Words(q[4]), 9, 600, Pale); key.HorizontalAlignment = HorizontalAlignment.Center; kbd.AddChild(key);
            var words = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; Hud.Wide(words); words.AddThemeConstantOverride("separation", 1); int i = 0; foreach (var p in q[5].EnumerateArray()) if (i++ > 3) words.AddChild(p[1].GetString() == "b" ? Hud.Text(MapPage.Words(p), 12, 800, Pale, .04f) : Small(p));
            var row = new MenuRow(n, off ? null : () => game.Asks.Enqueue(a => a.press("actMenuBody", n)), sel) { Modulate = new Color(1, 1, 1, off ? .5f : 1) }; var h = Hud.Row<HBoxContainer>(row, kbd, words); h.AddThemeConstantOverride("separation", 11); rows.AddChild(row);
        }
        Callable.From(ResetSize).CallDeferred();   // (as high as its lines, also when there are fewer than before)
    }
    /// The small line under a name: words, and squares of colour (the one that is chosen has a gold edge).
    static Control Small(JsonElement p)
    {
        var h = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; h.AddThemeConstantOverride("separation", 3); int i = 0, all = p.GetArrayLength() - 4;
        foreach (var c in p.EnumerateArray()) if (i++ > 3)
            {
                if (c.ValueKind == JsonValueKind.String) { var l = Hud.Text(c.GetString().Trim(), 10, 500, Grey); if (all == 1) { l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new(335, 0); Hud.Wide(l); } h.AddChild(l); continue; }
                bool chosen = c[2].GetString().EndsWith(" on"); var b = Hud.Box(MapPage.Of(c), 4); b.BorderColor = chosen ? Gold : new(1, 1, 1, .35f); b.SetBorderWidthAll(chosen ? 2 : 1); var s = new Panel { CustomMinimumSize = chosen ? new(17, 17) : new(13, 13), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore }; s.AddThemeStyleboxOverride("panel", b); h.AddChild(s);
            }
        return h;
    }
    public Vector2? Knob(string text) { foreach (var r in rows.GetChildren()) if (r is Control c && Has(c, text)) return c.GetGlobalRect().GetCenter(); return null; static bool Has(Node n, string t) { if (n is Label l && l.Text.StartsWith(t)) return true; foreach (var c in n.GetChildren()) if (Has(c, t)) return true; return false; } }
}
public partial class MenuRow : PanelContainer
{
    static readonly Color Cyan = new(100 / 255f, 228 / 255f, 232 / 255f); static StyleBoxFlat Of(Color c, Color edge) { var b = Hud.Box(c, 9, 10, 8); b.BorderColor = edge; return b; }
    static readonly StyleBoxFlat plain = Of(new(1, 1, 1, .04f), new(1, 1, 1, .09f)), under = Of(Cyan with { A = .1f }, Cyan with { A = .35f }), chosen = Of(Cyan with { A = .14f }, Cyan with { A = .55f }); readonly Action press; readonly bool sel;
    public MenuRow(int n, Action press, bool sel) { this.press = press; this.sel = sel; MouseFilter = MouseFilterEnum.Stop; MouseDefaultCursorShape = press == null ? CursorShape.Arrow : CursorShape.PointingHand; Look(false); }
    void Look(bool over) => AddThemeStyleboxOverride("panel", sel ? chosen : over && press != null ? under : plain);
    public override void _Notification(int what) { if (what == NotificationMouseEnter) Look(true); else if (what == NotificationMouseExit) Look(false); }
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { press?.Invoke(); AcceptEvent(); } }
}
