using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Godot;

namespace PortMeridian;

/// Port Meridian, stages 0 and 1: Free Roam, played from the browser version's own rules, drawn by Godot.
/// Options, after `--`: --seed=name  --far or --normal (how far you see and detail reaches; without it the game chooses by the graphics card, as in the browser)  --fps (no vsync)  --at=x,y (with --shots: the town nearest to there, in the game's 0.1 m units)
///   --compare[=folder] (stage 1's pictures beside the browser game's)  --light=screen, field or plain (how light comes back from walls: see Bounced)
///   --look=neon (the Blackout's colours)
///   --quality=low, medium, high or best (Quality.cs; without it what F5 last chose, else by the graphics card)  --costs (what each part of the picture costs this card, then quit)
///   --shots=folder (pictures, then quit; with --part=start, town, roof, roll or you only those)  --drive=seconds (the F9 drive once, its numbers, then quit; --rain for rain)  --walk=seconds (F2: on foot through the middle of town, in and out of buildings; 600 if not said)  --journey=km (F4: so far along the motorway, round a city, back by air; --speed=km/h, --rounds=times)  --check (no pictures: does it all add up?)
public partial class Main : Node3D
{
    GameThread game; World world; Camera3D cam; DirectionalLight3D sun; Godot.Environment env; ShaderMaterial sky; Label text, title; readonly List<SpotLight3D> spots = []; readonly List<OmniLight3D> omnis = [];
    readonly List<Step> steps = []; Step shown; double delay = .035; bool f3; string note = ""; double noteUntil; readonly Dictionary<string, string> opt = [];
    static readonly Dictionary<Key, string> Codes = [];

    public override void _Ready()
    {
        Mem.Setup();
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        { var li = System.Array.Find(OS.GetCmdlineUserArgs(), a => a.StartsWith("--licences=")); if (li != null) { File.WriteAllText(li[11..], Licences()); System.Environment.Exit(0); } }
        { var st = System.Array.Find(OS.GetCmdlineUserArgs(), a => a.StartsWith("--sound-test=")); if (st != null) { Synth.Test(st[13..]); System.Environment.Exit(0); } }
        { var cs = System.Array.Find(OS.GetCmdlineUserArgs(), a => a.StartsWith("--check-saves=")); if (cs != null) { var d = cs[14..]; if (OS.GetCmdlineUserArgs().Contains("--verify")) { System.Environment.Exit(Store.Verify(d)); } Store.Torture(d); } }
        foreach (var a in OS.GetCmdlineUserArgs()) { var p = a.TrimStart('-').Split('=', 2); opt[p[0]] = p.Length > 1 ? p[1] : ""; }
        for (var k = Key.A; k <= Key.Z; k++) Codes[k] = "Key" + (char)k; for (var k = Key.Key0; k <= Key.Key9; k++) Codes[k] = "Digit" + (char)k;
        foreach (var (k, c) in new[] { (Key.Space, "Space"), (Key.Shift, "ShiftLeft"), (Key.Ctrl, "ControlLeft"), (Key.Up, "ArrowUp"), (Key.Down, "ArrowDown"), (Key.Left, "ArrowLeft"), (Key.Right, "ArrowRight"), (Key.Tab, "Tab"), (Key.Equal, "Equal"), (Key.Minus, "Minus"), (Key.KpAdd, "NumpadAdd"), (Key.KpSubtract, "NumpadSubtract") }) Codes[k] = c;

        string data = ProjectSettings.GlobalizePath("res://data"); if (!OS.HasFeature("editor")) data = Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "data");
        try { Version = File.ReadAllText(Path.Combine(data, "version.txt")).Trim(); } catch (IOException) { Version = ProjectSettings.GetSetting("application/config/version").AsString() + " (from the source)"; }
        cam = new Camera3D { KeepAspect = Camera3D.KeepAspectEnum.Height, Current = true, CullMask = 0xFFFFF & ~Rain.OnlyCover }; AddChild(cam);
        sun = new DirectionalLight3D { Layers = Rain.NoCover, ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowMaxDistance = 500, DirectionalShadowBlendSplits = true, ShadowBias = .06f, ShadowNormalBias = 1.2f, LightAngularDistance = .4f }; AddChild(sun);
        sky = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sky.gdshader") };
        env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky, RadianceSize = Sky.RadianceSizeEnum.Size256, ProcessMode = Sky.ProcessModeEnum.Realtime }, AmbientLightSource = Godot.Environment.AmbientSource.Sky, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Agx, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth, FogSkyAffect = 0, FogAerialPerspective = 1, FogDepthCurve = .85f, SsaoEnabled = true, SsaoRadius = 1.8f, SsaoIntensity = 2.2f, SsaoLightAffect = .12f, GlowEnabled = true, GlowIntensity = .45f, GlowBloom = 0, GlowHdrThreshold = 1.6f };
        AddChild(new WorldEnvironment { Environment = env });
        for (int i = 0; i < Spots; i++) { var l = new SpotLight3D { Visible = false }; AddChild(l); spots.Add(l); } for (int i = 0; i < 24; i++) { var l = new OmniLight3D { Visible = false }; AddChild(l); omnis.Add(l); }
        var ui = new CanvasLayer(); AddChild(ui); text = new Label { Position = new(18, 150) }; text.AddThemeFontSizeOverride("font_size", 13); text.AddThemeConstantOverride("outline_size", 5); text.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, .8f)); ui.AddChild(text);
        title = new Label { Position = new(14, 40) }; title.AddThemeFontSizeOverride("font_size", 26); ui.AddChild(title);
        if (opt.ContainsKey("fps")) DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        string card = RenderingServer.GetVideoAdapterName(); bool pictures = opt.ContainsKey("compare") || opt.ContainsKey("shots") || opt.ContainsKey("costs"); direct = opt.Keys.Any(k => k is "compare" or "shots" or "costs" or "check" or "ride" or "walk" or "journey" or "drive" or "direct" or "cities" or "hear" or "soak"); titled = opt.GetValueOrDefault("part") == "title" || opt.ContainsKey("cities") || opt.ContainsKey("soak"); if (!direct) { set = Settings.Load(opt.GetValueOrDefault("saves") is { Length: > 0 } own ? own : ProjectSettings.GlobalizePath("user://")); GetTree().AutoAcceptQuit = false; GetWindow().FilesDropped += f => { foreach (var x in f) Bring(x); }; if (set.Full && !opt.ContainsKey("window")) DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen); if (!set.Sync) DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); hudScale = (float)set.Size; }
        level = opt.GetValueOrDefault("quality") ?? (pictures ? "best" : set.Quality ?? Quality.For(card)); if (Array.IndexOf(Quality.Names, level) < 0) { GD.PushError("no such quality: " + level); level = "medium"; }
        RenderingServer.ViewportSetMeasureRenderTime(GetViewport().GetViewportRid(), true);
        game = new GameThread(data, opt.GetValueOrDefault("seed", direct ? "harbor-falcon-42" : ""), opt.ContainsKey("far") ? "far" : opt.ContainsKey("normal") || level is "low" or "medium" ? "normal" : null, RenderingServer.GetVideoAdapterName(), Spots) { Neon = opt.GetValueOrDefault("look") == "neon", Direct = direct && !titled, ViewAsked = direct || opt.ContainsKey("far") || opt.ContainsKey("normal"), Saves = direct && !opt.ContainsKey("saves") ? null : new Store(opt.GetValueOrDefault("saves") is { Length: > 0 } sd ? sd : ProjectSettings.GlobalizePath("user://saves")) }; hud = new Hud(game) { Do = Do }; hud.Title.Open = !direct || titled; hud.Shown = set.Hud; Labels(); hud.Title.Edition = Version.Split(' ')[0]; ui.AddChild(hud); ui.MoveChild(hud, 0); lamps = new Lamps(this, GetWorld3D().Scenario); rain = new Rain(this, GetWorld3D().Scenario); world = new World(GetWorld3D().Scenario); Bounced(opt.GetValueOrDefault("light", "screen"));
        if (opt.ContainsKey("compare")) { DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled); var w = GetWindow(); var z = opt.GetValueOrDefault("size", "1920x1080").Split('x'); size = new(int.Parse(z[0]), int.Parse(z[1])); w.ContentScaleMode = Window.ContentScaleModeEnum.Viewport; w.ContentScaleAspect = Window.ContentScaleAspectEnum.Keep; w.ContentScaleSize = size; }
        if (opt.ContainsKey("compare") || opt.ContainsKey("shots") || opt.ContainsKey("check")) { game.FixedStep = 1 / 60.0; Picture(false); }   // nothing is drawn but the pictures: without a graphics card that is most of the time
        if (RenderingServer.GetVideoAdapterName().Contains("llvmpipe")) { GetViewport().Msaa3D = Viewport.Msaa.Disabled; RenderingServer.DirectionalShadowAtlasSetSize(2048, false); env.SsaoEnabled = env.GlowEnabled = false; }   // drawn by the processor
        if (opt.ContainsKey("costs")) DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        if (game.FixedStep == 0 && !opt.ContainsKey("silent") || opt.ContainsKey("sound")) { game.Heard = heard = new Sound(Path.Combine(data, "music")); AddChild(heard); Loud(); }
        Resized(); GetWindow().SizeChanged += Resized; game.Start();
        if (opt.ContainsKey("mem")) new System.Threading.Thread(() => { while (true) { System.Threading.Thread.Sleep(10000); Console.WriteLine($"{GameThread.Now:F0} s, {world?.Count} meshes, {game.Ops.Count} to come: C# {GC.GetGCMemoryInfo().TotalCommittedBytes >> 20}, the game's engine {game.HeapHeld >> 20} + {game.HeapOutside >> 20}, the far towns' {game.WorkerHeld >> 20}\n{Mem.Report()}"); } }) { IsBackground = true }.Start();
        if (opt.ContainsKey("compare")) Compare(opt["compare"]); else if (opt.ContainsKey("shots")) Shots(opt["shots"]); else if (opt.ContainsKey("check")) Check(); else if (opt.ContainsKey("ride")) AutoRide(); else if (opt.ContainsKey("cities")) Cities(); else if (opt.ContainsKey("hear")) Hear(opt["hear"]); else if (opt.TryGetValue("soak", out var mins)) Soak(double.Parse(mins)); else if (opt.ContainsKey("try")) Try(); else if (opt.ContainsKey("costs")) Costs(); else if (opt.TryGetValue("walk", out var foot)) AutoWalk(double.TryParse(foot, out var secs) ? secs : 600); else if (opt.TryGetValue("journey", out var far)) AutoJourney(double.TryParse(far, out var km) ? km : 100); else if (opt.TryGetValue("drive", out var d)) AutoDrive(double.Parse(d));
    }
    string level; Quality quality;
    void Use(Quality q)
    {
        quality = q; bool cpu = RenderingServer.GetVideoAdapterName().Contains("llvmpipe"); if (cpu) q = q with { Msaa = 0, Shadow = 2048, Corners = false };   // drawn by the processor (the cloud)
        q.Apply(GetViewport(), sun, env, byMoon); if (cpu) GetViewport().ScreenSpaceAA = Viewport.ScreenSpaceAAEnum.Disabled; if (bounced != q.Back) Bounced(q.Back); lamps.Shadows = q.LampShadows; rain.Mirrors = q.Mirror > 0; rain.Streaks(q.Rain); rain.Covers = q.Cover; world.TreeReach(q.Trees);
    }
    float CardMs => (float)RenderingServer.ViewportGetMeasuredRenderTimeGpu(GetViewport().GetViewportRid());
    /// Draw or don't (pictures, checks). Godot draws all the same whenever something new waits to go to the card, so the picture itself is switched off as well.
    void Picture(bool on) { RenderingServer.RenderLoopEnabled = on; RenderingServer.ViewportSetUpdateMode(GetViewport().GetViewportRid(), on ? RenderingServer.ViewportUpdateMode.Always : RenderingServer.ViewportUpdateMode.Disabled); }
    float hudScale = 1; Vector2I told; Vector2I size;   // of the picture, when it isn't the window's own
    Vector2I Size => size.X > 0 ? size : GetWindow().Size;
    void Resized() { var s = Size; if (size.X == 0) { var w = GetWindow(); float k = Math.Clamp(Math.Min(s.X / 1280f, s.Y / 720f), .7f, 4) * hudScale; if (Math.Abs(k - hud.Over.Per) > .001f) { hud.Over.Per = k; w.ContentScaleFactor = k; hud.Over.QueueRedraw(); } if (s == told) return; told = s; } game.Asks.Enqueue(a => a.resize(s.X, s.Y)); }
    public override void _ExitTree() { heard?.End(); game.Join(); world.Clear(); lamps.Clear(); rain.Clear(); }

    // ---- the game's state on the screen
    bool mapWas, held; Hud hud; double hudAt, sceneX, sceneY;   // the point the scene is drawn round, in the game's units
    readonly List<float> frames = []; double lastFrame; double prepMs, takeMs;
    public override void _Process(double delta)
    {
        double now = GameThread.Now; if (lastFrame > 0) { frames.Add((float)((now - lastFrame) * 1000)); if (frames.Count > 4000) frames.RemoveRange(0, 2000); log?.Frame((float)((now - lastFrame) * 1000), this); journey?.Frame((float)((now - lastFrame) * 1000), this); } lastFrame = now;
        if (!game.Running || game.Failed) { title.Text = game.Failed ? game.Status : direct ? "PORT MERIDIAN\n" + game.Status + "..." : ""; hud.Title.Busy(game.Status.ToUpperInvariant() + " …"); hud.Title.Fade((float)delta); if (!game.Running) return; } else title.Text = direct && Warming && warmFrom > 0 ? "PORT MERIDIAN\ngetting ready..." : "";
        if (!world.Ready) { world.Setup(game.Textures, game); game.Textures = default; Use(Quality.Of(level)); if (opt.TryGetValue("light", out var way)) Bounced(way); }
        Input_(); double t0 = GameThread.Now; world.Take(game, busy ? 200 : 2.5); double t1 = GameThread.Now;
        while (game.Steps.TryDequeue(out var s)) { steps.Add(s); double late = now - s.Time + 1 / 60.0; delay = late > delay ? delay + (late - delay) * .25 : delay + (late - delay) * .01; }
        delay = Math.Clamp(delay, .018, .12); Cover(now);
        while (steps.Count > 40) { game.Spare.Enqueue(steps[0]); steps.RemoveAt(0); }
        if (steps.Count > 0) Draw(now); double t2 = GameThread.Now;
        takeNow = (t1 - t0) * 1000; takeMs += (t1 - t0) * 1000 * .05 - takeMs * .05; prepMs += (t2 - t1) * 1000 * .05 - prepMs * .05; Readout(); Sweep(); hud.Show((float)Math.Min(.1, now - hudAt), cam, sceneX, sceneY); hudAt = now;
        if (hud.Page != mapWas) { mapWas = hud.Page; if (!mapWas && !direct && !set.Told) { set.Told = true; set.Save(); string q = level; if (set.Quality == null) game.Asks.Enqueue(a => a.say($"Picture quality {q.ToUpperInvariant()}, chosen for your graphics card. F5 changes it.")); } if (mapWas) { held = Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Captured; Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Visible; } else if (held || !direct) Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Captured; }   // the pointer, while there is something to point at
    }
    // ---- a city that is being built holds the game for some seconds: until most of what stands round you is there, a dark curtain, and the title says why
    ColorRect cover; double steppedAt, coverFrom; float covered; double lastStep = -1;
    void Cover(double now)
    {
        if (steps.Count > 0 && steps[^1].H[0] != lastStep || hud.Pause.Open) { lastStep = steps.Count > 0 ? steps[^1].H[0] : -1; steppedAt = now; } if (direct) { hud.Title.Busy(""); return; } if (cover == null) { cover = new ColorRect { Color = new Color(.02f, .025f, .03f, 0), MouseFilter = Control.MouseFilterEnum.Ignore }; cover.SetAnchorsPreset(Control.LayoutPreset.FullRect); title.GetParent().AddChild(cover); title.GetParent().MoveChild(cover, 0); }
        bool still = now - steppedAt > .6; if (still && coverFrom == 0) coverFrom = now; if (coverFrom > 0 && !still && (steps[^1].H[31] <= 12 && game.Ops.Count <= 4 || now - steppedAt > 0 && now - coverFrom > 14)) coverFrom = 0;
        covered = Mathf.MoveToward(covered, coverFrom > 0 || Warming ? 1 : 0, coverFrom > 0 ? .2f : .04f); cover.Color = cover.Color with { A = covered }; hud.Title.Busy(still ? "BUILDING THE CITY …" : ""); if (covered > .5f && !hud.Title.Open) title.Text = "building the city ...";
    }
    /// C# clears up its young objects whenever it thinks fit: left alone it waits for a mountain of them, and every thread stands still
    /// for up to a quarter of a second. So it is told to after every few megabytes, when there is next to nothing to do.
    long sweptAt; int sweeps;
    void Sweep() { long made = GC.GetTotalAllocatedBytes(); if (made - sweptAt < SweepAfter) return; sweptAt = made; GC.Collect(++sweeps % 8 == 0 ? 1 : 0, GCCollectionMode.Forced, true); }
    static readonly long SweepAfter = long.Parse(System.Environment.GetEnvironmentVariable("PM_SWEEP") ?? "3") << 20;
    const int Spots = 128;     // lights at once; at VIEW DISTANCE: FAR the game has up to 240, the nearest are taken
    bool busy;     // pictures: take every mesh that is ready
    void Draw(double now)
    {
        // meshes come and go in the order the game says, so a step's list of them counts from when all before it are in
        int k = steps.Count - 1; while (k >= 0 && steps[k].Ops > world.Applied) k--; if (k >= 0 && steps[k] != shown) { shown = steps[k]; world.Hide(shown.H, (long)shown.Ox, (long)shown.Oy); world.Show(shown); }
        int i = steps.Count - 1; double at = game.FixedStep > 0 ? double.MaxValue : now - delay; while (i > 0 && steps[i].Time > at) i--;
        var a = steps[i]; var b = steps[Math.Min(i + 1, steps.Count - 1)]; float t = b == a ? 1 : (float)Math.Clamp((at - a.Time) / Math.Max(1e-6, b.Time - a.Time), 0, 1);
        for (int q = 0; q < i - 1 && steps.Count > 3 && steps[0] != shown; q++) { game.Spare.Enqueue(steps[0]); steps.RemoveAt(0); }
        world.Origin(b.Ox, b.Oy); sceneX = b.Ox; sceneY = b.Oy; double q0 = GameThread.Now; world.Parts(a, b, t); double q1 = GameThread.Now; world.Folk(a, b, t); world.Loose(b); double q2 = GameThread.Now; Camera(a, b, t); double q3 = GameThread.Now; Light(b, a, t); Warm(b); double q4 = GameThread.Now; void M(int n, double v) { stateNow[n] = v * 1000; stateMs[n] += (v * 1000 - stateMs[n]) * .1; } M(0, q1 - q0); M(1, q2 - q1); M(2, q3 - q2); M(3, q4 - q3);
    }
    // ---- the first time a thing is drawn, the graphics driver makes its shader, and the picture stands still for it: up to 1.7 s on the owner's machine
    // at the start of a drive in the rain (2026-12-29). So one of everything is drawn behind the title while the game loads: rain, wet mirrors, lamps
    // with shadows and their glow, headlights. The driver remembers them until the next version of the game.
    const int WarmFrames = 12, WarmOn = 8; int warm = -1; double warmFrom; ColorRect curtain; public bool Warming => warm < WarmFrames;
    void Warm(Step b)
    {
        if (!Warming) return; if (!opt.ContainsKey("warm") && (opt.ContainsKey("compare") || opt.ContainsKey("shots") || opt.ContainsKey("check"))) { warm = WarmFrames; return; }   // (--warm: with pictures too, to see that nothing of it stays)
        if (warmFrom == 0) { warmFrom = GameThread.Now; curtain = new ColorRect { Color = new Color(.02f, .025f, .03f) }; curtain.SetAnchorsPreset(Control.LayoutPreset.FullRect); title.GetParent().AddChild(curtain); title.GetParent().MoveChild(curtain, 0); }
        if (warm < 0 && (b.H[31] > 12 || game.Ops.Count > 4) && GameThread.Now - warmFrom < 6) return;   // most of what stands round you is in
        warm++; bool on = warm < WarmOn; var at = cam.Position - cam.Basis.Z * 8; world.Warm(on, at); if (on || warm == WarmOn) { lamps.Warm(on, at); rain.Warm(on, env, warm < WarmOn / 2, cam.Position, cam.Position + new Vector3((float)(b.Ox * .1), 0, (float)(b.Oy * .1))); }   // (then a few frames as it will be)
        if (on) foreach (var l in new Light3D[] { spots[0], omnis[0] }) { l.Position = at + Vector3.Up * 3; l.LightEnergy = .01f; l.Visible = true; } if (!Warming) { curtain.QueueFree(); curtain = null; new System.Threading.Thread(Mem.Trim) { IsBackground = true }.Start(); }
    }
    readonly double[] stateMs = new double[4], stateNow = new double[4]; double takeNow;   // vehicles' parts, loose triangles, camera, light
    static double Mix(double a, double b, double t) => a + (b - a) * t;
    void Camera(Step a, Step b, float t)
    {
        var A = a.H; var B = b.H; if (Math.Abs(A[3] - B[3]) + Math.Abs(A[4] - B[4]) > 400 || A[240] != B[240]) A = B;
        double x = Mix(A[3], B[3], t), y = Mix(A[4], B[4], t), z = Mix(A[5], B[5], t), yaw = A[6] + Math.IEEERemainder(B[6] - A[6], Math.Tau) * t, pitch = Mix(A[7], B[7], t), roll = Mix(A[8], B[8], t), focal = Mix(A[9], B[9], t);
        var f = new Vector3((float)(Math.Cos(yaw) * Math.Cos(pitch)), (float)Math.Sin(pitch), (float)(Math.Sin(yaw) * Math.Cos(pitch))); var r = new Vector3((float)-Math.Sin(yaw), 0, (float)Math.Cos(yaw)); var u = r.Cross(f); if (roll != 0) { r = r.Rotated(f, (float)roll); u = u.Rotated(f, (float)roll); }
        var p = new Vector3((float)((x - b.Ox) * .1), (float)(z * .1), (float)((y - b.Oy) * .1)); cam.Transform = new Transform3D(new Basis(r, u, -f), p);
        const float near = .25f; float h = (float)(near / focal); cam.SetFrustum(h, new Vector2(0, (float)((B[10] - .5) * h)), near, 7000);   // the horizon stands above the middle, as in the browser
        world.Look(p, (float)B[23], new Vector2((float)((B[43] - b.Ox) * .1), (float)((B[44] - b.Oy) * .1)), (float)(focal * Size.Y), (float)B[52], new Vector3((float)B[45], (float)B[46], (float)B[47]));
    }
    // ---- light that comes back from walls and ground, three ways (--light=): `plain` only what light.gdshaderinc works out from
    // the way a wall faces; `screen` with SSIL, from what is in the picture; `field` with SDFGI, from the city's shape round you
    Lamps lamps; Rain rain;
    string bounced = ""; float given = 1;
    void Bounced(string how) { bounced = how; env.SsilEnabled = how == "screen"; env.SsilRadius = 9; env.SsilIntensity = 1.4f; env.SdfgiEnabled = how == "field"; env.SdfgiCascades = 6; env.SdfgiMinCellSize = .4f; env.SdfgiUseOcclusion = true; env.SdfgiEnergy = 1.25f; env.SdfgiReadSkyLight = true; given = how == "field" ? .25f : how == "screen" ? .8f : 1; }
    bool byMoon;   // whose shadows they are
    double skyAt = -1; Vector3 lastHor; float lastFlash; readonly Vector4[] glowAt = new Vector4[6]; readonly Vector3[] glowC = new Vector3[6];
    // ---- in a room: no sun, no sky, no rain; the light its lamps throw, and a little that comes from everywhere
    bool indoors; ColorRect dark;
    void Room(double[] h, double ox, double oy)
    {
        bool on = h[240] > .5; world.Room(on, (float)((h[241] - ox) * .1), (float)((h[242] - oy) * .1));
        if (on != indoors)
        {
            indoors = on; env.BackgroundMode = on ? Godot.Environment.BGMode.Color : Godot.Environment.BGMode.Sky; env.BackgroundColor = new Color(.012f, .014f, .017f); env.AmbientLightSource = on ? Godot.Environment.AmbientSource.Color : Godot.Environment.AmbientSource.Sky; env.ReflectedLightSource = on ? Godot.Environment.ReflectionSource.Disabled : Godot.Environment.ReflectionSource.Sky; env.FogEnabled = !on; skyAt = -1;
            for (int i = 0; i < 20; i++) spots[i].ShadowEnabled = on;
        }
        RenderingServer.GlobalShaderParameterSet("pm_close", h[245] > .5 ? 2.2f : 0f);
        if (dark == null) { dark = new ColorRect { Color = new Color(0, 0, 0, 0), MouseFilter = Control.MouseFilterEnum.Ignore }; dark.SetAnchorsPreset(Control.LayoutPreset.FullRect); title.GetParent().AddChild(dark); title.GetParent().MoveChild(dark, 0); }
        float fade = (float)Math.Min(1, h[244] * 1.4); dark.Color = new Color(0, 0, 0, fade); dark.Visible = fade > .002f;
    }
    void Lit(Step b, double day)
    {
        sun.Visible = false; env.TonemapExposure = .8f; env.AmbientLightColor = new Color(1, .96f, .9f); env.AmbientLightEnergy = .24f + .16f * (float)day; env.AmbientLightSkyContribution = 0;
        foreach (var n in new[] { "pm_bounce", "pm_city" }) RenderingServer.GlobalShaderParameterSet(n, Vector3.Zero); RenderingServer.GlobalShaderParameterSet("pm_low", 0f); RenderingServer.GlobalShaderParameterSet("pm_room", new Vector4(.1f, .1f, .1f, 0));
    }
    void Light(Step b, Step a, float t)
    {
        var h = b.H; Room(h, b.Ox, b.Oy); var s = new Vector3((float)h[11], (float)h[13], (float)h[12]).Normalized(); float night = (float)h[15], day = (float)h[14], dusk = (float)h[16], clear = (float)h[60], cloud = (float)h[54], storm = (float)h[57], flash = (float)h[59];
        Vector3 C(int i) { double k = Math.Max(h[17], Math.Max(h[18], Math.Max(h[19], Math.Max(h[20], Math.Max(h[21], h[22]))))) > 1.5 ? 1 / 255.0 : 1; return new((float)(h[i] * k), (float)(h[i + 1] * k), (float)(h[i + 2] * k)); }
        // the sun's own colour: what is left of it after the air it comes through, more of it the lower it stands
        float air = 1 / (Math.Max(s.Y, 0) + .06f), sunUp = Mathf.SmoothStep(-.02f, .05f, s.Y); var hor = C(17); var top = C(20);
        var white = new Vector3(MathF.Exp(-.028f * air), MathF.Exp(-.062f * air), MathF.Exp(-.135f * air)) * 3.6f * sunUp * (.6f + .4f * Mathf.SmoothStep(0, .3f, s.Y)); var sunCol = white * Mathf.Lerp(clear, 1, .02f); float bright = Mathf.Lerp(.75f, 1.55f, day);
        bool moon = s.Y < -.03f; var d = moon ? -s : s; if (Math.Abs(d.Y) < .03f) d.Y = .03f; sun.LookAtFromPosition(Vector3.Zero, -d.Normalized(), Math.Abs(d.Y) > .99f ? Vector3.Right : Vector3.Up);
        var c = moon ? new Vector3(.02f, .026f, .042f) * clear * Mathf.SmoothStep(-.03f, -.12f, s.Y) : sunCol; float peak = Math.Max(1e-4f, Math.Max(c.X, Math.Max(c.Y, c.Z))); sun.LightEnergy = peak; sun.LightColor = new Color(c.X / peak, c.Y / peak, c.Z / peak).LinearToSrgb(); sun.Visible = peak > .002f; if (moon != byMoon) { byMoon = moon; quality.Sun(sun, moon); }   // (it has no light at all at that moment) sun.LightSpecular = .45f;
        env.TonemapExposure = Mathf.Lerp(1.3f, .56f, day) * (1 - .12f * dusk * day); env.AmbientLightEnergy = 1; env.AmbientLightSkyContribution = .4f;   // the rest grey, as bright as the sky: a street sees walls as well, and pure sky turned its shade teal
        var mid = new Color((hor.X + top.X) / 2, (hor.Y + top.Y) / 2, (hor.Z + top.Z) / 2).SrgbToLinear(); float grey = (mid.R * .3f + mid.G * .5f + mid.B * .2f) * bright + .016f * night * (1 + .6f * cloud) + .5f * flash; var haze = new Color(hor.X, hor.Y, hor.Z).SrgbToLinear(); float hl = Math.Max(1e-4f, haze.R * .3f + haze.G * .5f + haze.B * .2f); var hue = new Vector3(haze.R / hl, haze.G / hl, haze.B / hl);   // at night the shade has the sky's colour, a city's own light in the air
        var tint = new Vector3(1.05f, 1, .97f).Lerp(new Vector3(Math.Min(hue.X, 2.6f), hue.Y, Math.Min(hue.Z, 2.6f)), night * .6f); env.AmbientLightColor = new Color(grey * tint.X, grey * tint.Y, grey * tint.Z).LinearToSrgb();
        var along = new Vector3(s.X, 0, s.Z).Normalized(); var ground = sunCol * new Vector3(.17f, .165f, .14f) * (.25f + Math.Max(s.Y, 0)) * given; RenderingServer.GlobalShaderParameterSet("pm_bounce", ground); RenderingServer.GlobalShaderParameterSet("pm_to_sun", along);
        var shine = new Vector3(grey, grey, grey); RenderingServer.GlobalShaderParameterSet("pm_room", new Vector4(shine.X + sunCol.X * .10f, shine.Y + sunCol.Y * .10f, shine.Z + sunCol.Z * .10f, game.FixedStep > 0 ? 0 : (float)(GameThread.Now % 3600))); RenderingServer.GlobalShaderParameterSet("pm_city", (shine * .30f + sunCol * (.10f + .10f * Math.Max(s.Y, 0))) * day + new Vector3(.030f, .024f, .018f) * night); RenderingServer.GlobalShaderParameterSet("pm_wind", new Vector4((float)h[62] * .1f, (float)h[63] * .1f, game.FixedStep > 0 ? 40 : (float)(GameThread.Now % 3600), 0)); RenderingServer.GlobalShaderParameterSet("pm_low", moon ? 0 : 1 - Mathf.SmoothStep(.05f, .4f, s.Y));
        env.FogLightColor = new Color(hor.X, hor.Y, hor.Z); env.FogDepthBegin = (float)h[25] * .1f * .4f; env.FogDepthEnd = (float)h[26] * .1f; env.FogLightEnergy = bright; env.FogDensity = 1;
        // the sky is worked out anew ten times a second, for its clouds; when a picture is taken they stand still
        double now = GameThread.Now; if (now - skyAt > .1 || (hor - lastHor).Length() > .01f || Math.Abs(flash - lastFlash) > .02f)
        {
            skyAt = now; lastHor = hor; lastFlash = flash; for (int i = 0; i < 6; i++) { int o = 67 + i * 7; glowAt[i] = new Vector4((float)h[o], (float)h[o + 1], (float)h[o + 2], (float)h[o + 3]); glowC[i] = new Vector3((float)h[o + 4], (float)h[o + 5], (float)h[o + 6]); } sky.SetShaderParameter("glow_at", glowAt); sky.SetShaderParameter("glow_c", glowC); sky.SetShaderParameter("hills", h[65]); void P(string n, Variant v) => sky.SetShaderParameter(n, v); P("hor", hor); P("top", top); P("sun_dir", s); P("sun_col", sunCol); P("town", (game.Neon ? hue * .022f : new Vector3(.034f, .027f, .021f)) * night * (1 + .8f * cloud) * (float)h[66]); P("stars", night); P("day", day); P("dusk", dusk * clear); P("cloud", cloud); P("dark", storm); P("bright", bright); P("flash", flash); P("t", game.FixedStep > 0 ? 40f : (float)(now % 36000));
        }
        if (indoors) Lit(b, h[243]);
        if (game.Statics is { } st) { game.Statics = null; lamps.Take(st.x, st.y, st.a, st.n, st.walls); }
        lamps.Show(b.Ox, b.Oy, indoors ? 0 : night * Mathf.SmoothStep(.12f, .4f, night), Math.Clamp((float)h[56] * .9f + (float)h[55] * .55f, 0, 1), (float)h[58], cam.Position, -cam.Basis.Z, (float)(h[9] * Size.Y));
        rain.Show(env, indoors ? 0 : (float)h[58], indoors ? 0 : (float)h[55], (float)h[62], (float)h[63], cam.Position, cam.Position + new Vector3((float)(b.Ox * .1), 0, (float)(b.Oy * .1)), (float)(h[9] * Size.Y), (float)Size.X / Size.Y, !indoors && h[61] > .5, (float)Math.Max(0, h[28]) * .1f, (shine * .9f + new Vector3(.02f, .02f, .02f)) * (.5f + .5f * day), game.FixedStep > 0, !indoors && h[64] > .5);
        int ns = 0, no = 0; const int L = GameThread.LightFloats; float sx = (float)(a.Ox - b.Ox), sy = (float)(a.Oy - b.Oy);
        for (int i = 0; i < b.Nl; i += L)
        {
            var q = b.Lights.AsSpan(i, L); float x = q[0], y = q[1]; if (i < a.Nl) { var w = a.Lights.AsSpan(i, L); if (MathF.Abs(w[0] + sx - x) + MathF.Abs(w[1] + sy - y) < 60) { x = Mathf.Lerp(w[0] + sx, x, t); y = Mathf.Lerp(w[1] + sy, y, t); } }
            Light3D l; float most = Math.Max(q[4], Math.Max(q[5], q[6])); if (most < .004f) continue;
            if (q[11] > -1.5f) { if (ns >= spots.Count) continue; var o = spots[ns++]; o.SpotRange = q[3] * .1f; o.SpotAttenuation = 1.1f; o.SpotAngle = Mathf.RadToDeg(MathF.Acos(Math.Clamp(q[11], -.05f, 1))) * 1.05f; o.SpotAngleAttenuation = .8f; var dir = new Vector3(q[8], q[10], q[9]).Normalized(); o.Basis = Basis.LookingAt(dir, MathF.Abs(dir.Y) > .98f ? Vector3.Right : Vector3.Up); l = o; }
            else { if (no >= omnis.Count) continue; var o = omnis[no++]; o.OmniRange = q[3] * .1f; o.OmniAttenuation = 1.1f; l = o; }
            l.Position = new Vector3(x * .1f, q[2] * .1f, y * .1f); l.LightColor = new Color(q[4] / most, q[5] / most, q[6] / most); l.LightEnergy = most * 7; l.LightSpecular = .5f; l.Visible = true;
        }
        for (; ns < spots.Count; ns++) spots[ns].Visible = false; for (; no < omnis.Count; no++) omnis[no].Visible = false;
    }

    // ---- input
    double lookX, lookY;
    bool padWas;
    void Input_()
    {
        lock (game.Lock)
        {
            game.LookX += lookX * set.Mouse; game.LookY += lookY * set.Mouse; lookX = lookY = 0; var pads = Godot.Input.GetConnectedJoypads(); game.PadOn = pads.Count > 0; if (!game.PadOn) { if (padWas) { padWas = false; game.Asks.Enqueue(a => a.padGone()); } return; } padWas = true; int j = pads[0];
            JoyButton[] map = [JoyButton.A, JoyButton.B, JoyButton.X, JoyButton.Y, JoyButton.LeftShoulder, JoyButton.RightShoulder, JoyButton.Invalid, JoyButton.Invalid, JoyButton.Back, JoyButton.Start, JoyButton.LeftStick, JoyButton.RightStick, JoyButton.DpadUp, JoyButton.DpadDown, JoyButton.DpadLeft, JoyButton.DpadRight, JoyButton.Guide];
            for (int i = 0; i < 17; i++) game.PadButtons[i] = i is 6 or 7 ? Math.Max(0, Godot.Input.GetJoyAxis(j, i == 6 ? JoyAxis.TriggerLeft : JoyAxis.TriggerRight)) : Godot.Input.IsJoyButtonPressed(j, map[i]) ? 1 : 0;
            for (int i = 0; i < 4; i++) game.PadAxes[i] = Godot.Input.GetJoyAxis(j, (JoyAxis)i);
        }
    }
    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouseMotion m && Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Captured) { lookX += m.Relative.X; lookY += m.Relative.Y; }
        else if (e is InputEventMouseButton { Pressed: true } && !hud.Page) Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Captured;
        else if (e is InputEventKey { Echo: false } k)
        {
            if (hud.Title.Open && k.PhysicalKeycode is not (Key.F1 or Key.F3 or Key.F5 or Key.F11)) { if (k.Pressed && !hud.Title.Typing && k.PhysicalKeycode is Key.Enter or Key.KpEnter && game.Running) game.Asks.Enqueue(a => a.press("startButton", -1)); return; }   // (letters go into the seed)
            if (k.Pressed && !f3 && k.PhysicalKeycode is Key.F2 or Key.F4 or Key.F6 or Key.F7 or Key.F8 or Key.F9 or Key.F10) return;   // for testers, who have their lines open (F3): a touch of F9 took the wheel out of your hands
            if (k.Pressed) switch (k.PhysicalKeycode)
                {
                    case Key.Escape: if (!hud.Title.Open) { game.Asks.Enqueue(a => a.key("Escape", true)); game.Asks.Enqueue(a => a.key("Escape", false)); } return;
                    case Key.F1: Do("hud"); return;
                    case Key.F3: Do("times"); return;
                    case Key.F9: StartDrive(180); return;
                    case Key.F2: _ = StartWalkAsync(600); return;
                    case Key.F4: _ = StartJourneyAsync(100, 400, 1); return;
                    case Key.F5: Do("quality"); return;
                    case Key.F7: rain.Mirrors = !rain.Mirrors; Say("screen-space reflections in the wet: " + (rain.Mirrors ? "on" : "off")); return;
                    case Key.F6: wetBy = !wetBy; game.Asks.Enqueue(a => a.weather(wetBy ? "rain" : "clear")); return;
                    case Key.F8: Bounced(bounced switch { "screen" => "field", "field" => "plain", _ => "screen" }); Say("light that comes back: " + bounced); return;
                    case Key.F10: game.Asks.Enqueue(a => a.clock(steps.Count > 0 && steps[^1].H[14] > .5 ? 22 * 60 : 13 * 60)); return;
                    case Key.F11: Do("full"); return;
                }
            if (Codes.TryGetValue(k.PhysicalKeycode, out var code)) { bool down = k.Pressed; game.Asks.Enqueue(a => a.key(code, down)); }
        }
    }
    Sound heard; void Loud() { Sound.Loud(set.All, set.Effects, 1); double v = set.Radio; game.Asks.Enqueue(a => a.radio(v)); }
    /// The version of the release and the build: data/version.txt, made by build-linux.sh.
    public static string Version { get; private set; } = "0";
    static string Licences()
    {
        var s = new StringBuilder("Godot Engine\n\n" + Engine.GetLicenseText() + "\n\nWhat is in it:\n"); foreach (var c in Engine.GetCopyrightInfo()) { s.Append($"\n{c["name"]}\n"); foreach (var p in c["parts"].AsGodotArray<Godot.Collections.Dictionary>()) s.Append($"  (c) {string.Join("\n  (c) ", p["copyright"].AsStringArray())}\n  Licence: {p["license"]}\n"); }
        foreach (var (k, v) in Engine.GetLicenseInfo()) s.Append($"\n\n=== {k}\n\n{v}\n"); return s.ToString();
    }
    bool direct, titled; Settings set = new();
    /// What the game's buttons and keys ask of the window (page.js and frame.js: host.Write with a 4).
    void Do(string what)
    {
        bool full = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
        switch (what)
        {
            case "times": f3 = !f3; textAt = 0; break;
            case "full": full = !full; DisplayServer.WindowSetMode(full ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed); set.Full = full; break;
            case "sync": set.Sync = !set.Sync; DisplayServer.WindowSetVsyncMode(set.Sync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled); break;
            case "mouse": set.Mouse = Next(set.Mouse, .25, .5, .75, 1, 1.25, 1.5, 2, 3); break;
            case "all": set.All = Next(set.All, 0, .2, .4, .6, .8, 1); Loud(); break; case "effects": set.Effects = Next(set.Effects, 0, .2, .4, .6, .8, 1); Loud(); break; case "radio": set.Radio = Next(set.Radio, 0, .2, .4, .58, .8, 1); Loud(); break;
            case "hud": hud.Shown = set.Hud = !hud.Shown; break;
            case "size": set.Size = Next(set.Size, .8, 1, 1.2, 1.4); hudScale = (float)set.Size; Resized(); break;
            case "quality": level = Quality.Names[(Array.IndexOf(Quality.Names, level) + 1) % Quality.Names.Length]; Use(Quality.Of(level)); set.Quality = level; set.Save(); Labels(); Say("quality: " + level + ((level is "low" or "medium") == game.View > 1 ? " (how far you see changes at the next start)" : "")); break;
            case "quit": _ = Leave(); return;
            case "bring": DisplayServer.ClipboardSet(BrowserLine); hud.Text("toast", "A line of text is on your clipboard. In the browser's game press F12, choose Console, paste it. Then drop the file it saves onto this window."); return;
            default: if (what.StartsWith("copy ")) DisplayServer.ClipboardSet(what[5..]); return;
        }
        set.Save(); Labels(); static double Next(double v, params double[] l) { int i = Array.FindIndex(l, q => q > v + .01); return l[i < 0 ? 0 : i]; }
    }
    void Labels() { static string On(bool b) => b ? "ON" : "OFF"; foreach (var (id, v) in new[] { ("qualityName", level?.ToUpperInvariant()), ("fullName", On(set.Full)), ("syncName", On(set.Sync)), ("mouseName", $"{set.Mouse * 100:F0}%"), ("hudName", On(set.Hud)), ("sizeName", $"{set.Size * 100:F0}%"), ("allName", $"{set.All * 100:F0}%"), ("effectsName", $"{set.Effects * 100:F0}%"), ("radioName", $"{set.Radio * 100:F0}%") }) hud?.Text(id, v); }
    // what the browser's game keeps, all of it, as a file
    const string BrowserLine = "(()=>{const o={};for(let i=0;i<localStorage.length;i++){const k=localStorage.key(i);if(k.startsWith('pm.'))o[k]=localStorage.getItem(k)}const a=document.createElement('a');a.href=URL.createObjectURL(new Blob([JSON.stringify(o)]));a.download='port-meridian-saves.json';a.click()})()";
    void Bring(string file) { string s; try { if (new FileInfo(file).Length > 20 << 20) return; s = File.ReadAllText(file); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return; } game.Asks.Enqueue(a => a.bring(s)); }
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest) { if (direct) GetTree().Quit(); else _ = Leave(); } else if (what == NotificationApplicationFocusOut && game is { Running: true }) game.Asks.Enqueue(a => a.blur()); }
    bool leaving;
    /// Saved, on the disk, gone. A city that is just being built is not waited for longer than three seconds: there is nothing in it yet.
    async System.Threading.Tasks.Task Leave()
    {
        if (leaving) return; leaving = true; bool saved = false; if (game.Running && !game.Failed) { game.Asks.Enqueue(a => { try { a.save(); } finally { saved = true; } }); double t = GameThread.Now; while (!saved && GameThread.Now - t < 3) await Next(); } game.Saves?.Flush(3000); set.Save(); GetTree().Quit();
    }
    bool wetBy;   // F6: rain, or none
    void Say(string s) { note = s; noteUntil = GameThread.Now + 8; }

    // ---- the readout, and the drive that measures (F9)
    static float At(List<float> sorted, double q) => sorted.Count == 0 ? 0 : sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * q))];
    double textAt; string body = "";
    void Readout()
    {
        double now = GameThread.Now; if (now < textAt || steps.Count == 0) return; textAt = now + .25; var h = steps[^1].H; var sb = new StringBuilder(); string msg = now < noteUntil ? note + "\n" : "";
        if (h[28] >= 0) sb.Append($"{h[28] / 10 * 3.6:F0} km/h   "); else sb.Append("E: get in   ");
        sb.Append("F3 numbers · F5 quality: " + level + " · F9 test drive · F4 journey (24 min) · F2 walk (10 min) · F6 rain · F10 day or night · F11 full screen · Esc\n").Append(msg); if (h[34] >= 0) sb.Append($"test drive {h[34] * 100:F0}%\n");
        if (f3)
        {
            var f = frames.TakeLast(240).Order().ToList(); var g = game.Times.TakeLast(240).Order().ToList();
            sb.Append($"{(f.Count > 0 ? 1000 / f.Average() : 0):F0} fps   frame: middle {At(f, .5):F1} ms, 99% {At(f, .99):F1}, longest {At(f, 1):F1}   the card {CardMs:F1} ms   (new meshes {takeMs:F2}, state {prepMs:F2}, HUD {hud.Ms:F2}, the radar drawn {Canvas.DrawMs:F2})\n");
            sb.Append($"game's steps: middle {At(g, .5):F1} ms, 99% {At(g, .99):F1}, longest {At(g, 1):F1}   behind {delay * 1000:F0} ms\n");
            sb.Append($"{world.Count} meshes, {world.Triangles / 1000} thousand triangles, {world.DrawnParts} vehicle parts   to come {h[31]:F0} + {game.Ops.Count}\n");
            sb.Append($"game's memory {game.HeapBytes >> 20} MB, all {System.Environment.WorkingSet >> 20} MB   {RenderingServer.GetVideoAdapterName()}");
        }
        text.Text = body = sb.ToString(); text.Visible = f3 || now < noteUntil || h[34] >= 0;   // for testers: F3
    }
    /// How many pipelines the graphics driver has had to make so far, for whatever reason.
    static readonly RenderingServer.RenderingInfo[] Pipes = [RenderingServer.RenderingInfo.PipelineCompilationsCanvas, RenderingServer.RenderingInfo.PipelineCompilationsMesh, RenderingServer.RenderingInfo.PipelineCompilationsSurface, RenderingServer.RenderingInfo.PipelineCompilationsDraw, RenderingServer.RenderingInfo.PipelineCompilationsSpecialization];
    static long[] Kinds() => Pipes.Select(w => (long)RenderingServer.GetRenderingInfo(w)).ToArray();
    static long Shaders() => Kinds().Take(4).Sum();
    sealed class Log
    {
        readonly StringBuilder csv = new("ms,share,step_ms,meshes,to_come\n"); public readonly List<float> F = [], G = []; public string Who = ""; public double Heap, All; double gen; int parts; readonly double pause0 = GC.GetTotalPauseDuration().TotalMilliseconds; readonly int[] gc0 = [GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2)]; readonly long made0 = GC.GetTotalAllocatedBytes(); readonly List<(float, string)> Slow = [];   // the frames over 24 ms, and what this side did in them: what isn't in it is Godot's drawing or the system
        public readonly List<float> Card = []; public string Level; readonly long sh0 = Shaders(); long shd = Shaders(); long[] kinds = Kinds(); readonly List<string> Made = [];
        public void Frame(float ms, Main m) { Level = m.level; Card.Add(m.CardMs); var h = m.steps.Count > 0 ? m.steps[^1].H : null; if (h == null) return; F.Add(ms); csv.Append($"{ms:F2},{h[34]:F3},{h[42]:F2},{m.world.Count},{h[31]:F0}\n"); double c = GC.GetTotalPauseDuration().TotalMilliseconds; long sh = Shaders(); if (sh != shd) { var k = Kinds(); Made.Add($"{h[34]:F3} ({ms:F0} ms: for a mesh {k[1] - kinds[1]}, a surface {k[2] - kinds[2]}, in the middle of drawing {k[3] - kinds[3]})"); kinds = k; } if (ms > 24) Slow.Add((ms, $"{ms,5:F0} ms at {h[34]:F3}: " + $"new meshes {m.takeNow:F1}, vehicles {m.stateNow[0]:F1}, loose {m.stateNow[1]:F1}, camera {m.stateNow[2]:F1}, light {m.stateNow[3]:F1}, new kinds of vehicle part {World.NewParts - parts}, C#'s own clearing up {c - gen:F1}, shaders compiled {sh - shd}")); gen = c; shd = sh; parts = World.NewParts; Heap = Math.Max(Heap, m.game.HeapBytes); if (F.Count % 30 == 0) { long all = System.Environment.WorkingSet; if (all > All) { All = all; var g = m.game; Who = $"the game's engine {g.HeapHeld >> 20} MB and {g.HeapOutside >> 20} in arrays, the far towns' engine {g.WorkerHeld >> 20}, C# {GC.GetGCMemoryInfo().TotalCommittedBytes >> 20}, on the card {(long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) >> 20}"; } } }
        public string End(Main m, string way)
        {
            float hz = DisplayServer.ScreenGetRefreshRate(); bool held = hz > 1 && DisplayServer.WindowGetVsyncMode() != DisplayServer.VSyncMode.Disabled; var f = F.Order().ToList(); var g = G.Order().ToList(); var c = Card.Order().ToList(); bool ok(double v, double lim) => v <= lim; string mark(bool b) => b ? "yes" : "NO"; var size = m.GetWindow().Size;
            var s = $"Port Meridian {Version}: the test drive\n{DateTime.Now:yyyy-MM-dd HH:mm}   {RenderingServer.GetVideoAdapterName()}   {OS.GetProcessorName()}   {size.X} x {size.Y}   detail {(m.game.View > 1 ? "far" : "normal")}\n{way}\n\n"
                + $"frames {f.Count}, {1000 / f.Average():F0} a second\nframe ms: middle {At(f, .5):F1}, 99 in 100 {At(f, .99):F1}, longest {At(f, 1):F1}\ncard ms:  middle {At(c, .5):F1}, 99 in 100 {At(c, .99):F1}, longest {At(c, 1):F1}   (the graphics card's own work; quality: {Level})\nstep ms:  middle {At(g, .5):F1}, 99 in 100 {At(g, .99):F1}, longest {At(g, 1):F1}\nmemory: the game's {Heap / 1048576:F0} MB, all {All / 1048576:F0} MB\n  of that at its highest: {Who}\n{Mem.Report()}shaders compiled on the way: {Shaders() - sh0}{(Made.Count > 0 ? ", at " + string.Join(", ", Made.Take(30)) : "")}\n\n"
                + $"{(held ? $"99 frames in 100 in time for the screen ({hz:F0} a second; {f.Count(v => v > 1500 / hz)} came late): {mark(ok(At(f, .99), 1500 / hz))}" : $"99 frames in 100 within 16.7 ms: {mark(ok(At(f, .99), 16.9))}")}\nno frame over 33 ms: {mark(ok(At(f, 1), 33.4))}\n99 steps in 100 within 33 ms: {mark(ok(At(g, .99), 33.4))}\nno step over 50 ms: {mark(ok(At(g, 1), 50))}\nunder 4 GB in all: {mark(All < 4L << 30)}\n";
            var longs = m.game.Longs.ToArray().OrderDescending().ToList(); int over = G.Count(v => v > 50);
            string more = $"\nframes over 24 ms: {Slow.Count}. The longest, and what was done before them (the rest is Godot's drawing, or waiting):\n" + string.Join("\n", Slow.OrderByDescending(q => q.Item1).Take(12).Select(q => q.Item2)) + $"\n\nC#'s own clearing up: {GC.CollectionCount(0) - gc0[0]} times ({GC.CollectionCount(1) - gc0[1]} deeper, {GC.CollectionCount(2) - gc0[2]} whole), {GC.GetTotalPauseDuration().TotalMilliseconds - pause0:F0} ms in all, for {(GC.GetTotalAllocatedBytes() - made0) >> 20} MB made\n\nsteps over 50 ms: {over}. Those over 40 ms, how far along the way and what they were doing:\n" + string.Join("\n", longs) + "\n";
            string dir = ProjectSettings.GlobalizePath("user://"), name = $"drive-{DateTime.Now:yyyyMMdd-HHmmss}"; File.WriteAllText(Path.Combine(dir, name + ".txt"), s + more); File.WriteAllText(Path.Combine(dir, name + ".csv"), csv.ToString()); return s + "\nwritten to " + Path.Combine(dir, name + ".txt");
        }
    }
    /// A journey's own report: each leg by itself, and the memory all the way.
    sealed class Journey(string what, string[] legs)
    {
        readonly List<(float, string)> slow = []; long shd = Shaders(); double paused = GC.GetTotalPauseDuration().TotalMilliseconds;
        readonly string[] Legs = legs; readonly bool rounds = legs[0] == "motorway"; readonly List<float>[] f = [[], [], [], []], c = [[], [], [], []], g = [[], [], [], []]; readonly List<string> mem = []; readonly double[] most = new double[4]; readonly double from = GameThread.Now; double next, wide, first; int round = 1; int leg;
        public void Step(float ms) => g[leg].Add(ms);
        public void Frame(float ms, Main m)
        {
            var h = m.steps[^1].H; if (h[238] >= 0) { if (rounds && h[238] < leg) round++; leg = (int)h[238]; } f[leg].Add(ms); c[leg].Add(m.CardMs); wide = Math.Max(wide, Math.Max(Math.Abs(h[3] - m.steps[^1].Ox), Math.Abs(h[4] - m.steps[^1].Oy)) * .1); double t = GameThread.Now - from; { long sh = Shaders(); double p = GC.GetTotalPauseDuration().TotalMilliseconds; if (ms > 24) slow.Add((ms, $"{ms,5:F0} ms at {t / 60:F2} min, {Legs[leg]}: new meshes {m.takeNow:F1}, vehicles {m.stateNow[0]:F1}, loose {m.stateNow[1]:F1}, camera {m.stateNow[2]:F1}, light {m.stateNow[3]:F1}, C#'s own clearing up {p - paused:F1}, shaders compiled {sh - shd}")); shd = sh; paused = p; } if (t < next) return; next = t + 30;
            var k = m.game; double all = System.Environment.WorkingSet >> 20; if (first == 0) first = all; most[leg] = Math.Max(most[leg], all); mem.Add($"{t / 60,6:F1} {round,6} {h[239],7:F1}  {Legs[leg],-13}{all,7:F0}{k.HeapBytes >> 20,8}{k.HeapHeld >> 20,8}{k.HeapOutside >> 20,8}{k.WorkerHeld >> 20,8}{GC.GetGCMemoryInfo().TotalCommittedBytes >> 20,8}{(long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed) >> 20,8}{m.world.Count,8}"); GD.Print(mem[^1]);
        }
        public string End(Main m, string way)
        {
            string Row(int l) { if (f[l].Count == 0 || g[l].Count == 0) return $"{Legs[l],-13} -"; var F = f[l].Order().ToList(); var C = c[l].Order().ToList(); var G = g[l].Order().ToList(); return $"{Legs[l],-13}{At(F, .5),7:F1}{At(F, .99),7:F1}{At(F, 1),7:F1}{At(C, .5),9:F1}{At(C, .99),7:F1}{At(G, .5),9:F1}{At(G, .99),7:F1}{At(G, 1),7:F1}{G.Count(v => v > 50),8}{most[l],9:F0}"; }
            var size = m.GetWindow().Size; var s = $"Port Meridian {Version}: the {what}\n{DateTime.Now:yyyy-MM-dd HH:mm}   {RenderingServer.GetVideoAdapterName()}   {OS.GetProcessorName()}   {size.X} x {size.Y}   detail {(m.game.View > 1 ? "far" : "normal")}   quality {m.level}\n{way}\n\n             frame ms: middle, 99 in 100, longest   card ms   step ms: middle, 99, longest, over 50   memory at most, MB\n" + string.Join("\n", Enumerable.Range(0, 4).Select(Row)) + $"\n\nThe camera was never further than {wide:F0} m from the middle of the scene (past some kilometres things would shake).\n\nMemory, MB:\n   min  round      km  where            all    game    held  arrays     far      C#    card  meshes\n" + string.Join("\n", mem) + "\n\nsteps over 40 ms, the longest first:\n" + string.Join("\n", m.game.Longs.ToArray().OrderDescending().Take(25)) + $"\n\nframes over 24 ms: {slow.Count}. The longest, and what was done before them (the rest is Godot's drawing, or waiting):\n" + string.Join("\n", slow.OrderByDescending(q => q.Item1).Take(15).Select(q => q.Item2)) + "\n";
            string file = ProjectSettings.GlobalizePath($"user://{what}-{DateTime.Now:yyyyMMdd-HHmmss}.txt"); File.WriteAllText(file, s); return s + "\nwritten to " + file;
        }
    }
    /// Brakes until the car stands, then out of it: E does nothing while it rolls.
    async System.Threading.Tasks.Task<bool> GetOut()
    {
        for (int i = 0; i < 10 && steps[^1].H[28] >= 0 && !game.Failed; i++) { game.Asks.Enqueue(a => a.key("Space", true)); await Wait(2); game.Asks.Enqueue(a => a.key("Space", false)); game.Asks.Enqueue(a => a.key("KeyE", true)); await Wait(.2); game.Asks.Enqueue(a => a.key("KeyE", false)); await Wait(1.5); }
        return steps[^1].H[28] < 0;
    }
    async System.Threading.Tasks.Task<string> StartJourneyAsync(double km, double kmh, int rounds)
    {
        while (Warming && !game.Failed) await Next(); if (journey != null || log != null || steps.Count == 0) return null; if (steps[^1].H[28] < 0) { game.Asks.Enqueue(a => a.key("KeyE", true)); await Wait(.2); game.Asks.Enqueue(a => a.key("KeyE", false)); await Wait(2); }
        var j = new Journey("journey", ["motorway", "to the city", "city, night", "flight"]); game.Times.Clear(); game.Longs.Clear();
        for (int n = 0; n < rounds && !game.Failed; n++)
        {
            string said = null; game.Asks.Enqueue(a => { try { said = (string)a.journey(km, kmh); } catch (Exception e) { said = e.Message; } }); while (said == null) await Next(); way = said; Say(said); if (!said.Contains("km in")) { GD.Print(said); return null; }
            await Wait(.5); journey = j; while (steps[^1].H[34] >= 0 && !game.Failed) { while (game.Times.TryDequeue(out var ms)) j.Step(ms); await Next(); } journey = null; await Wait(3);
        }
        var s = j.End(this, way + (rounds > 1 ? $", {rounds} times" : "")); GD.Print(s); Say(s); noteUntil = GameThread.Now + 60; return s;
    }
    /// From the nearest station to the next by train (--ride), measured from the doors' closing to the platform there. With `shot`: pictures on the way.
    async System.Threading.Tasks.Task<string> Ride(Func<string, System.Threading.Tasks.Task> shot = null)
    {
        async System.Threading.Tasks.Task<string> Now() { string s = null; game.Asks.Enqueue(a => s = (string)a.railSays()); while (s == null && !game.Failed) await Next(); return s ?? ""; } async System.Threading.Tasks.Task Key(string c) { game.Asks.Enqueue(a => a.key(c, true)); await Steps(3); game.Asks.Enqueue(a => a.key(c, false)); await Steps(6); }
        if (!await GetOut()) { GD.Print("not out of the car"); return null; } game.Asks.Enqueue(a => a.station()); await Settle(200); if (shot != null) await shot("hall"); await Key("KeyE"); if (shot != null) await shot("departures"); await Key("Digit1"); game.Asks.Enqueue(a => a.platform()); await Steps(60);
        double since = GameThread.Now; while (!(await Now()).EndsWith(" in") && !game.Failed) { if (GameThread.Now - since > 400) { GD.Print("no train came: " + await Now()); return null; } await Steps(20); } if (shot != null) await shot("platform"); await Key("KeyE"); await Steps(60); if (await Now() is var on && !on.StartsWith("aboard")) { GD.Print("not aboard: " + on); return null; } if (shot != null) await shot("aboard");
        while ((await Now()).StartsWith("aboard") && !game.Failed) await Steps(10); game.Times.Clear(); var l = new List<float>(); var f = new List<float>(); int k = 0; double from = GameThread.Now; while ((await Now()).StartsWith("ride") && !game.Failed) { while (game.Times.TryDequeue(out var ms)) l.Add((float)ms); f.AddRange(frames.TakeLast(1)); if (shot != null && ++k % 25 == 10 && k < 90) await shot("ride-" + k / 25); await Steps(shot != null ? 12 : 1); }
        await Steps(30); if (shot != null) await shot("there"); while (game.Times.TryDequeue(out var ms)) l.Add((float)ms); l.Sort(); return l.Count < 100 ? null : $"a ride of {GameThread.Now - from:F0} s: steps {At(l, .5):F1} ms in the middle, 99 in 100 {At(l, .99):F1}, longest {l[^1]:F0}";
    }
    async void AutoRide() { await Settle(120); busy = false; await Wait(1); var s = await Ride(); GD.Print(s ?? "no ride"); GetTree().Quit(s == null || game.Failed ? 1 : 0); }
    async System.Threading.Tasks.Task<string> StartWalkAsync(double seconds)
    {
        while (Warming && !game.Failed) await Next(); if (journey != null || log != null || steps.Count == 0) return null; await GetOut();
        string said = null; game.Asks.Enqueue(a => { try { said = (string)a.walk(seconds); } catch (Exception e) { said = e.Message; } }); while (said == null) await Next(); Say(said); if (!said.Contains("on foot")) { GD.Print(said); return null; }
        var j = new Journey("walk", ["street, midday", "inside, day", "street, rain, night", "inside, night"]); double t = GameThread.Now; while (GameThread.Now - t < 12) await Next();   // (the middle of town has to come first: not counted)
        game.Times.Clear(); game.Longs.Clear(); journey = j; while (steps[^1].H[34] >= 0 && !game.Failed) { while (game.Times.TryDequeue(out var ms)) j.Step(ms); await Next(); } journey = null;
        string how = null; game.Asks.Enqueue(a => how = (string)a.walked()); while (how == null) await Next(); var s = j.End(this, said + "\n" + how); GD.Print(s); Say(s); noteUntil = GameThread.Now + 60; return s;
    }
    async void AutoWalk(double seconds) { await Settle(120); busy = false; await Wait(1); var s = await StartWalkAsync(seconds); GetTree().Quit(s == null || game.Failed ? 1 : 0); }
    Journey journey; async void AutoJourney(double km) { await Settle(120); busy = false; await Wait(1); var s = await StartJourneyAsync(km, opt.TryGetValue("speed", out var v) ? double.Parse(v) : 400, opt.TryGetValue("rounds", out var n) ? int.Parse(n) : 1); GetTree().Quit(s == null || game.Failed ? 1 : 0); }
    Log log; string way = "";
    async System.Threading.Tasks.Task<string> StartDriveAsync(double seconds)
    {
        while (Warming && !game.Failed) await Next(); if (log != null || steps.Count == 0) return null;
        if (steps[^1].H[28] < 0) { game.Asks.Enqueue(a => a.key("KeyE", true)); await Wait(.2); game.Asks.Enqueue(a => a.key("KeyE", false)); await Wait(2); }   // on foot: into the car beside you
        var said = new System.Threading.Tasks.TaskCompletionSource<string>(); game.Asks.Enqueue(a => { try { said.SetResult((string)a.drive(seconds)); } catch (Exception e) { said.SetResult(e.Message); } });
        while (!said.Task.IsCompleted) await Next(); way = said.Task.Result; Say(way); if (!way.Contains("km in")) return null;
        await Wait(.5); game.Times.Clear(); game.Longs.Clear(); log = new Log(); while (steps[^1].H[34] >= 0) { while (game.Times.TryDequeue(out var ms)) log.G.Add(ms); await Next(); }
        var s = log.End(this, way + (steps[^1].H[55] > .1 ? "; in the rain" : "; dry")); log = null; GD.Print(s); Say(s); noteUntil = GameThread.Now + 60; return s;
    }
    async void StartDrive(double seconds) => await StartDriveAsync(seconds);

    // ---- without anybody at the keys
    SignalAwaiter Next() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    async System.Threading.Tasks.Task Wait(double s) { double t = GameThread.Now + s; while (GameThread.Now < t) await Next(); }
    async System.Threading.Tasks.Task Settle(int least = 60) { busy = true; while (steps.Count == 0) { if (game.Failed) { GetTree().Quit(1); return; } await Next(); } double from = steps[^1].H[0]; while (!game.Failed && Tell() && (steps[^1].H[0] < from + least || steps[^1].H[31] > 0 && steps[^1].H[0] < from + 1500 || game.Ops.Count > 5)) await Next(); }
    async System.Threading.Tasks.Task Steps(int n) { double from = steps[^1].H[0]; while (!game.Failed && steps[^1].H[0] < from + n) await Next(); }
    double toldAt; bool Tell() { if (GameThread.Now > toldAt + 5) { toldAt = GameThread.Now; var h = steps[^1].H; GD.Print($"  {toldAt:F0} s: HUD {hud.Ms:F2} ms, the radar drawn {Canvas.DrawMs:F2}, step {h[0]:F0}, {h[42]:F1} ms, to come {h[31]:F0} + {game.Ops.Count}, {world.Count} meshes, frame {(frames.Count > 9 ? frames.TakeLast(9).Average() : 0):F1} ms (meshes {takeMs:F1}, state {prepMs:F1}: {string.Join(" ", stateMs.Select(v => v.ToString("F1")))})"); } return true; }
    async System.Threading.Tasks.Task GetIn() { game.Asks.Enqueue(a => a.key("KeyE", true)); await Settle(6); game.Asks.Enqueue(a => a.key("KeyE", false)); await Settle(120); }
    async void AutoDrive(double seconds) { if (opt.ContainsKey("rain")) game.Asks.Enqueue(a => a.weather("rain")); await Settle(120); busy = false; await Wait(1); var s = await StartDriveAsync(seconds); GetTree().Quit(s == null ? 1 : 0); }
    async void Shots(string dir)
    {
        Directory.CreateDirectory(dir);
        async System.Threading.Tasks.Task Shot(string name) { text.Visible = false; hud.Visible = opt.ContainsKey("hud"); double t0 = GameThread.Now; for (int i = 0; i < 4; i++) { Picture(i > 1); await Next(); } await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir, name + ".png")); Picture(false); var h = steps[^1].H; GD.Print($"{name} ({GameThread.Now - t0:F1} s): {world.Count} meshes, {world.Triangles} triangles, {world.DrawnParts} parts, {steps[^1].Nl / GameThread.LightFloats} lights, at {h[29]:F0}, {h[30]:F0}"); }
        void Clock(double m) => game.Asks.Enqueue(a => a.clock(m)); void Cam(string js) => game.Asks.Enqueue(a => a.cam(js));
        if (opt.TryGetValue("at", out var at))
        {   // far out: the same place over six steps of the camera's own, where a coarse origin would show as shaking
            var p = at.Split(',').Select(double.Parse).ToArray(); await Settle(5); await GetIn(); game.Asks.Enqueue(a => GD.Print("to " + (string)a.@goto(p[0], p[1]))); await Settle(300); game.Asks.Enqueue(a => GD.Print((string)a.toRoad())); Clock(780); await Settle(300);
            await Shot("far-town"); game.Asks.Enqueue(a => a.key("KeyW", true)); await Settle(90); await Shot("far-driving"); GetTree().Quit(); return;
        }
        bool Part(string p) => opt.GetValueOrDefault("part", p) == p; void Tap(string c) { game.Asks.Enqueue(a => a.key(c, true)); game.Asks.Enqueue(a => a.key(c, false)); }
        Clock(780); await Settle(Part("start") ? 250 : 60); if (Part("start")) await Shot("1-start"); await GetIn(); if (Part("start")) { await Shot("2-car"); Clock(1320); await Settle(90); await Shot("6-car-night"); }
        if (Part("town")) { Clock(780); Cam("air"); await Settle(120); await Shot("3-air"); Cam("street"); await Settle(200); await Shot("4-street-day"); Clock(1320); await Settle(90); await Shot("5-street-night"); }
        if (Part("roof")) { Clock(780); Cam("roof"); await Settle(300); await Shot("7-roof-day"); Clock(1320); await Settle(90); await Shot("8-roof-night"); }
        if (Part("roll"))
        {   // a car on its roof: from behind, from the seat, on fire, the explosion, the shell that is left
            double fire = -1; async System.Threading.Tasks.Task Till(double f) { for (int i = 0; i < 1500 && fire < f; i++) { game.Asks.Enqueue(a => fire = Convert.ToDouble(a.rolled(false))); await Steps(2); } }
            Clock(1140); Cam(""); await Settle(60); game.Asks.Enqueue(a => a.roll()); await Steps(50); await Shot("roll-1"); Tap("KeyV"); await Steps(5); await Shot("roll-2"); Tap("KeyV"); await Steps(5); Tap("KeyE"); await Steps(20); game.Asks.Enqueue(a => a.rolled(true)); await Till(3.2); await Shot("roll-3"); await Till(99); await Steps(5); await Shot("roll-4"); await Steps(40); await Shot("roll-5"); await Steps(400); await Shot("roll-6");
        }
        if (Part("world")) { Clock(840); foreach (var k in new[] { "homes", "factory", "deck", "church", "station", "tunnel", "stack", "airport", "lake" }) { game.Asks.Enqueue(a => GD.Print($"{k}: {a.cam(k)}")); await Settle(150); await Shot("world-" + k); } }
        if (opt.GetValueOrDefault("part", "") == "rooms")
        {   // one of each kind of inside: in at its door, a few steps, out again
            Clock(840); Cam(""); await Settle(60); if (steps[^1].H[28] >= 0) { Tap("KeyE"); await Settle(90); }
            foreach (var kind in opt.GetValueOrDefault("kinds", "house,office,store,warehouse,diner,church").Split(','))
            {
                string said = null; game.Asks.Enqueue(a => said = (string)a.door(kind)); await Settle(120); await Steps(4); Tap("KeyE"); await Settle(60); game.Asks.Enqueue(a => a.key("KeyW", true)); await Steps(45); game.Asks.Enqueue(a => a.key("KeyW", false)); await Settle(30); GD.Print($"{kind}: {said}, inside {steps[^1].H[240]}"); await Shot("room-" + kind);
                if (opt.ContainsKey("night")) { Clock(1320); await Settle(30); await Shot("room-" + kind + "-night"); Clock(840); }
                game.Asks.Enqueue(a => GD.Print("  " + (string)a.leave())); await Settle(30); GD.Print($"  out: inside {steps[^1].H[240]}");
            }
        }
        if (opt.GetValueOrDefault("part", "") == "vehicles")
        {   // each kind on the runway: from beside it, getting in, from behind, from the seat; aircraft in the air as well, and under the parachute
            async System.Threading.Tasks.Task Hold(string c, int n) { game.Asks.Enqueue(a => a.key(c, true)); await Steps(n); game.Asks.Enqueue(a => a.key(c, false)); await Steps(3); }
            Clock(opt.ContainsKey("night") ? 1320 : 840); Cam(""); await Settle(60); if (steps[^1].H[28] >= 0) { Tap("KeyE"); await Settle(90); }
            foreach (var kind in opt.GetValueOrDefault("kinds", "compact,sport,pickup,van,truck,bus,tow,plane,heli,jet,interceptor").Split(','))
            {
                bool air = kind is "plane" or "heli" or "jet" or "interceptor"; game.Asks.Enqueue(a => a.vehicle(kind)); await Settle(150); await Shot(kind + "-1"); await Hold("KeyE", 3); await Steps(air ? 50 : 22); await Shot(kind + "-2"); await Steps(120); await Shot(kind + "-3"); Tap("KeyV"); await Steps(12); await Shot(kind + "-4"); Tap("KeyV"); await Steps(6);
                if (air) { game.Asks.Enqueue(a => a.fly(900, kind == "heli" ? 200 : 900)); game.Asks.Enqueue(a => a.key("KeyW", true)); await Steps(40); await Shot(kind + "-5"); game.Asks.Enqueue(a => a.key("KeyW", false)); game.Asks.Enqueue(a => a.key("KeyE", true)); await Steps(2); await Wait(.8); await Steps(2); game.Asks.Enqueue(a => a.key("KeyE", false)); await Steps(40); await Shot(kind + "-6"); await Steps(1500); }
                else { if (opt.ContainsKey("hurt")) { game.Asks.Enqueue(a => a.damage(.8)); await Steps(70); await Shot(kind + "-7"); } await Hold("KeyE", 3); await Steps(80); }
            }
        }
        if (opt.GetValueOrDefault("part", "") == "hud")
        {   // the HUD at six moments (with --hud): on foot, driving, in the air, in a room, with a way to go, at a workshop
            Clock(840); Cam(""); await Settle(120); if (steps[^1].H[28] >= 0) { Tap("KeyE"); await Settle(90); } await Shot("hud-1"); Tap("KeyE"); await Settle(90); game.Asks.Enqueue(a => a.toRoad()); game.Asks.Enqueue(a => a.key("KeyW", true)); await Steps(150); await Shot("hud-2"); game.Asks.Enqueue(a => a.key("KeyW", false)); Tap("KeyQ"); await Steps(60); await Shot("hud-3");
            game.Asks.Enqueue(a => a.workshop()); await Settle(120); await Shot("hud-4"); await Hold2("KeyE"); game.Asks.Enqueue(a => a.vehicle("heli")); await Settle(120); await Hold2("KeyE"); await Steps(150); game.Asks.Enqueue(a => a.fly(900, 200)); await Steps(40); await Shot("hud-5"); game.Asks.Enqueue(a => a.fly(0, 0)); await Steps(60); await Hold2("KeyE"); await Steps(80);
            game.Asks.Enqueue(a => a.door("diner")); await Settle(120); await Hold2("KeyE"); await Settle(60); await Shot("hud-6"); async System.Threading.Tasks.Task Hold2(string c) { Tap(c); await Steps(4); }
        }
        if (opt.GetValueOrDefault("part", "") == "journal")
        {   // the journal, the garage, the departures (with --hud)
            Clock(840); Cam(""); await Settle(120); if (steps[^1].H[28] < 0) { Tap("KeyE"); await Steps(90); } Tap("KeyJ"); await Steps(20); await Shot("journal-1"); Tap("Digit2"); await Steps(20); await Shot("journal-2"); Tap("KeyJ"); game.Asks.Enqueue(a => a.workshop()); await Settle(120); Tap("KeyJ"); await Steps(6); Tap("Digit1"); await Steps(20); await Shot("journal-3"); Tap("KeyB"); await Steps(20); await Shot("journal-4"); Tap("KeyJ"); await Steps(20); Tap("KeyE"); await Steps(90); game.Asks.Enqueue(a => a.station()); await Settle(200); Tap("KeyE"); await Steps(20); await Shot("journal-5");
        }
        if (opt.GetValueOrDefault("part", "") == "ride") { Clock(840); Cam(""); await Settle(120); GD.Print(await Ride(n => Shot("train-" + n)) ?? "no ride"); }
        if (opt.GetValueOrDefault("part", "") == "title")
        {   // the title, a city typed in, the game, the pause (with --hud --saves=a folder)
            await Settle(120); await Shot("title-1"); game.Asks.Enqueue(a => a.press("seedDaily", -1)); await Settle(200); await Shot("title-2"); game.Asks.Enqueue(a => a.seed("harbor-falcon-42", true)); await Settle(200); Tap("Escape"); for (int i = 0; i < 30; i++) await Next(); await Shot("title-3"); Tap("Escape"); await Steps(10);
        }
        if (opt.GetValueOrDefault("part", "") == "map")
        {   // the map (with --hud): as it opens, far out, among the houses, with a route
            Clock(840); Cam(""); await Settle(120); Tap("KeyN"); await Steps(60); await Next(); await Shot("map-1"); game.Asks.Enqueue(a => { for (int i = 0; i < 6; i++) a.mouse("bigMapCanvas", "wheel", 400, 360, 0, 120); }); await Steps(40); await Shot("map-2"); game.Asks.Enqueue(a => { for (int i = 0; i < 22; i++) a.mouse("bigMapCanvas", "wheel", 485.2, 235.9, 0, -120); }); await Steps(60); await Shot("map-3");
            game.Asks.Enqueue(a => a.mouse("bigMapCanvas", "contextmenu", 380, 300, 2, 0)); game.Asks.Enqueue(a => a.mapAt(1500, 2000, .05)); await Steps(60); await Shot("map-4"); Tap("KeyN"); await Steps(20); await Shot("map-5"); GD.Print(await MapUsed(e => GetViewport().PushInput(e, true)) ?? "used");
        }
        if (opt.GetValueOrDefault("part", "") == "you")
        {   // on foot: standing, walking, running; into the car, at the wheel, out again
            async System.Threading.Tasks.Task Hold(string c, int n, string name) { game.Asks.Enqueue(a => a.key(c, true)); await Steps(n); await Shot(name); game.Asks.Enqueue(a => a.key(c, false)); }
            Clock(840); Cam(""); await Settle(150); if (steps[^1].H[28] >= 0) { Tap("KeyE"); await Settle(90); }
            await Shot("you-1"); await Hold("KeyD", 24, "you-2"); await Hold("KeyD", 5, "you-3"); game.Asks.Enqueue(a => a.key("ShiftLeft", true)); await Hold("KeyA", 40, "you-4"); game.Asks.Enqueue(a => a.key("ShiftLeft", false)); await Steps(30); await Shot("you-5");
            Tap("KeyE"); await Steps(20); await Shot("you-6"); await Steps(16); await Shot("you-7"); await Steps(60); await Shot("you-8"); Tap("KeyE"); await Steps(30); await Shot("you-9"); await Steps(60); Clock(1320); await Settle(90); await Shot("you-10");
        }
        if (Part("trees")) { Clock(900); foreach (var k in new[] { "tree", "pine", "wood" }) { Cam(k); await Settle(60); await Shot("trees-" + k); } }
        if (Part("rain"))
        {   // in the rain at night: the car from behind, and through its windscreen
            Clock(1380); Cam(""); game.Asks.Enqueue(a => a.weather("rain")); await Settle(120); game.Asks.Enqueue(a => GD.Print((string)a.toRoad())); await Settle(120); await Shot("rain-1"); Tap("KeyV"); await Steps(6); await Shot("rain-2");
        }
        GetTree().Quit();
    }
    /// What each part of the picture costs the graphics card (--costs): at four places everything is on, then one part after another is
    /// turned off or down, with everything on again in between; the card's own time, the middle of 60 frames.
    async void Costs()
    {
        while (!world.Ready || steps.Count == 0) await Next(); var full = quality; int many = int.TryParse(opt["costs"], out var m) ? m : 60; var lines = new List<string>(); var cost = new SortedDictionary<int, (string, List<float>)>(); var whole = new List<float>(); string names = "";
        async System.Threading.Tasks.Task<float> Ms() { for (int i = 0; i < Math.Min(12, many); i++) await Next(); var l = new List<float>(); for (int i = 0; i < many; i++) { await Next(); l.Add(CardMs); } l.Sort(); return l[many / 2]; }
        async System.Threading.Tasks.Task Calm() { busy = true; await Wait(1.5); double t = GameThread.Now, quiet = t; while (GameThread.Now - quiet < 2 && GameThread.Now - t < 60) { await Next(); if (steps.Count > 0 && steps[^1].H[31] + game.Ops.Count > 12) quiet = GameThread.Now; } GD.Print($"  settled after {GameThread.Now - t:F0} s"); busy = false;   // (a few small meshes are always on their way)
        }
        foreach (var (name, go) in new (string, Action<dynamic>)[] { ("noon", a => a.compare(0, 0)), ("night", a => a.compare(3, 2)), ("rain", a => a.compare(0, 3)), ("wood", a => { a.compare(-1, 0); a.clock(780); a.cam("wood"); }) })
        {
            names += $"{name,8}"; game.Asks.Enqueue(go); await Calm(); float was = await Ms(); whole.Add(was); int n = 0;
            foreach (var (what, q) in full.Without()) { Use(q); float ms = await Ms(); Use(full); float now = await Ms(); if (!cost.TryGetValue(n, out var c)) cost[n] = c = (what, []); c.Item2.Add((was + now) / 2 - ms); was = now; n++; }
            GD.Print($"measured: {name}");
        }
        string Row(string what, IEnumerable<float> v) => $"{what,-40}" + string.Concat(v.Select(x => $"{x,8:F2}")); foreach (var l in Quality.Names) lines.Add("");
        for (int k = 0; k < Quality.Names.Length; k++)
        {   // the levels as a whole, at the last two places
            var v = new List<float>(); Use(Quality.Of(Quality.Names[k])); foreach (var go in new Action<dynamic>[] { a => a.compare(0, 0), a => a.compare(3, 2), a => a.compare(0, 3), a => { a.compare(-1, 0); a.clock(780); a.cam("wood"); } }) { game.Asks.Enqueue(go); await Calm(); v.Add(await Ms()); } lines[k] = Row(Quality.Names[k], v);
        }
        string text = $"Port Meridian: what the picture costs\n{DateTime.Now:yyyy-MM-dd HH:mm}   {RenderingServer.GetVideoAdapterName()}   {Size.X} x {Size.Y}   detail {(game.View > 1 ? "far" : "normal")}\nThe graphics card's own time, ms a frame\n\n{"",-40}{names}\n{Row("everything on (best)", whole)}\n\nsaved by each part alone:\n" + string.Join("\n", cost.Values.Select(c => Row(c.Item1, c.Item2))) + "\n\nthe levels (F5):\n" + string.Join("\n", lines) + "\n";
        string file = ProjectSettings.GlobalizePath($"user://costs-{DateTime.Now:yyyyMMdd-HHmmss}.txt"); File.WriteAllText(file, text); GD.Print(text + "\nwritten to " + file); GetTree().Quit();
    }
    // Stage 1's comparison (host/src/places.js): eight places at four hours, the browser game's picture beside Godot's, one sheet an hour.
    // --compare=folder [--ways=screen,field] [--places=0,1,...] [--hours=0,1,2,3]
    async void Compare(string dir)
    {
        hud.Visible = opt.ContainsKey("hud");
        if (dir == "") dir = Path.Combine(ProjectSettings.GlobalizePath("user://"), $"compare-{DateTime.Now:yyyyMMdd-HHmm}"); Directory.CreateDirectory(dir); string data = ProjectSettings.GlobalizePath("res://../compare"); if (!OS.HasFeature("editor")) data = Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "compare");
        int[] Ns(string k, string d) => opt.GetValueOrDefault(k, d).Split(',').Select(int.Parse).ToArray(); var ways = opt.GetValueOrDefault("ways", opt.ContainsKey("quality") ? quality?.Back ?? Quality.Of(level).Back : "screen,field").Split(','); var places = Ns("places", "0,1,2,3,4,5,6,7"); var hours = Ns("hours", game.Neon ? "4,5" : "0,1,2,3"); const int W = 960, H = 540; var sheets = new Dictionary<int, Image>(); text.Visible = false; title.Visible = false;
        again: foreach (var i in places) foreach (var j in hours)
            {
                string name = null; game.Asks.Enqueue(a => name = (string)a.compare(i, j)); while (name == null && !game.Failed) await Next(); await Settle(j == hours[0] ? 90 : 40); if (game.Failed) { GD.Print(game.Status); GetTree().Quit(1); return; }
                if (!sheets.TryGetValue(j, out var sheet)) sheets[j] = sheet = Image.CreateEmpty(W * (ways.Length + 1), H * places.Length, false, Image.Format.Rgb8); int row = Array.IndexOf(places, i) * H; void Put(Image m, int col) { m.Convert(Image.Format.Rgb8); m.Resize(W, H, Image.Interpolation.Lanczos); sheet.BlitRect(m, new Rect2I(0, 0, W, H), new Vector2I(col * W, row)); }
                string there = Path.Combine(data, "browser", name + ".jpg"); if (File.Exists(there)) { File.Copy(there, Path.Combine(dir, name + "-browser.jpg"), true); Put(Image.LoadFromFile(there), 0); }
                for (int w = 0; w < ways.Length; w++)
                {   // light that comes back needs some frames to gather
                    bool soft = RenderingServer.GetVideoAdapterName().Contains("llvmpipe"); if (bounced != ways[w] || ways[w] == "field") { Bounced("plain"); await Next(); Bounced(ways[w]); } double t0 = GameThread.Now; Picture(true); int frames = (opt.TryGetValue("frames", out var many) ? int.Parse(many) : soft ? 8 : 60) + (ways[w] == "field" ? soft ? 10 : 120 : 0); var each = new List<double>(); for (int f = 0; f < frames; f++) { double f0 = GameThread.Now; await Next(); each.Add(GameThread.Now - f0); } each.Sort();
                    await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); var m = GetViewport().GetTexture().GetImage(); Picture(false); m.SaveJpg(Path.Combine(dir, $"{name}-{ways[w]}.jpg"), .9f); Put(m, w + 1); GD.Print($"{name} {ways[w]}: {frames} frames in {GameThread.Now - t0:F1} s, one in the middle {each[each.Count / 2] * 1000:F0} ms, the fastest {each[0] * 1000:F0}");
                }
            }
        foreach (var (j, m) in sheets) m.SaveJpg(Path.Combine(dir, $"sheet-{new[] { "noon", "dusk", "night", "rain", "neon", "neonrain" }[j]}.jpg"), .88f); if (opt.TryGetValue("watch", out var from))
        {   // tuning the shaders: they are read again from this folder, and the pictures taken again, each time the file `go` in it appears
            GD.Print("watching"); string go = Path.Combine(from, "go"); while (!File.Exists(go)) { await Next(); OS.DelayMsec(100); } File.Delete(go); world.Reload(from); sky.Shader.Code = File.ReadAllText(Path.Combine(from, "sky.gdshader")); foreach (var l in sheets.Values) l.Dispose(); sheets.Clear(); goto again;
        }
        GD.Print($"written to {dir}: left the browser game, then {string.Join(", ", ways)}"); GetTree().Quit();
    }
    /// `--try --saves=a folder`: a start as a player has it, worked with the window's own mouse and keys: a city typed in, played, stopped, a setting, QUIT. The second time in the
    /// same folder that city must be there.
    async void Try()
    {
        void Bad(string s) { GD.PushError(s); GetTree().Quit(1); } void Hand(Vector2 p) { foreach (bool d in new[] { true, false }) GetViewport().PushInput(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = MouseButton.Left, Pressed = d }, true); } void Press(Key k, long letter = 0) { foreach (bool d in new[] { true, false }) GetViewport().PushInput(new InputEventKey { PhysicalKeycode = k, Keycode = k, Unicode = letter, Pressed = d }, true); }
        GetWindow().Size = new(1280, 720); while (!game.Running && !game.Failed) await Next(); while (steps.Count < 5 && !game.Failed) await Next(); await Wait(1.5); bool again = File.Exists(Path.Combine(game.Saves.Folder, "pm.last.v1.json")); if (!hud.Title.Open) { Bad("no title"); return; } if (again && hud.Title.Seed != "oak-7") { Bad("the second start has " + hud.Title.Seed); return; }
        if (!again) { Hand(hud.Title.SeedAt); await Next(); if (!hud.Title.Typing) { Bad("no typing"); return; } hud.Title.All(); foreach (var c in "Oak-7") Press(c == '-' ? Key.Minus : c == '7' ? Key.Key7 : (Key)char.ToUpper(c), c); Press(Key.Enter); } else Hand(hud.Title.Where("startButton") ?? default);
        double t = GameThread.Now; while (hud.Title.Open && GameThread.Now - t < 40) await Next(); await Wait(2); if (hud.Title.Open) { Bad("PLAY does nothing"); return; } Press(Key.Escape); await Wait(1); if (!hud.Pause.Open) { Bad("Escape doesn't stop the game"); return; } double was = set.Mouse; if (hud.Pause.Where("gMouse") is not { } m) { Bad("no button"); return; } Hand(m); await Wait(.5); if (set.Mouse == was) { Bad("a setting doesn't change"); return; }
        Press(Key.Escape); await Wait(1); if (hud.Page) { Bad("Escape doesn't go on"); return; } Press(Key.Escape); await Wait(1); GD.Print($"tried: {(again ? "the same city again" : "a city typed in")}, stopped, mouse {set.Mouse}, and out"); Hand(hud.Pause.Where("gQuit") ?? default); await Wait(8); Bad("QUIT does nothing");
    }
    /// `--hear=folder` (with `--seconds=`): what comes out is recorded while a car is driven, the horn blown, the station changed, the radio muted; and is there a gap?
    async void Hear(string dir)
    {
        Directory.CreateDirectory(dir); while (!game.Running && !game.Failed) await Next(); await Wait(4); async System.Threading.Tasks.Task<string> Says() { string s = null; game.Asks.Enqueue(a => s = (string)a.radioSays()); while (s == null) await Next(); return s; }
        var rec = new AudioEffectRecord(); AudioServer.AddBusEffect(0, rec); int part = 0; async System.Threading.Tasks.Task Part(string what, double secs) { rec.SetRecordingActive(true); await Wait(secs); rec.SetRecordingActive(false); rec.GetRecording()?.SaveToWav(Path.Combine(dir, $"{++part}-{what}.wav")); GD.Print($"{what}: the radio {await Says()}; {heard.Playing()}; gaps {heard.Gaps}, the synth {heard.Took:F1} ms a second, {heard.Synth.Nodes} nodes"); }
        void Tap(string c, bool d) => game.Asks.Enqueue(a => a.key(c, d)); Tap("KeyE", true); await Wait(.2); Tap("KeyE", false); await Wait(3); await Part("standing", 3); game.Asks.Enqueue(a => a.toRoad()); Tap("KeyW", true); await Part("driving", 6); Tap("KeyH", true); await Wait(.1); Tap("KeyH", false); await Part("horn", 2); Tap("KeyW", false); Tap("KeyR", true); await Wait(.1); Tap("KeyR", false); await Part("next-station", 5); Tap("KeyM", true); await Wait(.1); Tap("KeyM", false); await Part("muted", 3); Tap("KeyM", true); await Wait(.1); Tap("KeyM", false); game.Asks.Enqueue(a => a.weather("rain")); await Wait(6); await Part("rain", 4); game.Asks.Enqueue(a => a.sound("explosion", 1, 0, 0)); await Part("explosion", 3); Tap("Escape", true); Tap("Escape", false); await Wait(1.5); await Part("pause", 3); Tap("Escape", true); Tap("Escape", false);
        double secs = double.Parse(opt.GetValueOrDefault("seconds", "0")), t = GameThread.Now; double told = 0; while (GameThread.Now - t < secs && !game.Failed) { if (GameThread.Now - told > 60) { told = GameThread.Now; GD.Print($"{(told - t) / 60:F0} min: gaps {heard.Gaps}, {heard.Playing()}, the synth {heard.Took:F1} ms a second, {heard.Synth.Nodes} nodes, {System.Environment.WorkingSet >> 20} MB"); } if (steps[^1].H[34] < 0) { game.Asks.Enqueue(a => a.drive(180)); await Wait(3); } await Next(); }
        GD.Print($"heard: gaps {heard.Gaps}"); GetTree().Quit(game.Failed || heard.Gaps > 0 ? 1 : 0);
    }
    /// `--soak=120`: so many minutes at a stretch: drives, walks, flights and trains, and a new city each third of the time. Memory, long steps, gaps in the sound.
    async void Soak(double minutes)
    {
        while (steps.Count == 0 && !game.Failed) await Next(); double t0 = GameThread.Now, told = 0, most = 0; int turn = 0, city = 0; var towns = new[] { "harbor-falcon-42", "alder-point-7", "cobalt-harbor-19" }; var all = new List<float>(); var third = new List<float>(); var said = new List<string>(); double T() => (GameThread.Now - t0) / 60;
        void Look(string what) { while (game.Times.TryDequeue(out var ms)) third.Add(ms); double mb = System.Environment.WorkingSet >> 20; most = Math.Max(most, mb); if (T() - told < 1) return; told = T(); GD.Print($"{T():F0} min, {towns[Math.Max(0, city - 1)]}, {what}: {mb:F0} MB (the game's engine {game.HeapHeld >> 20} + {game.HeapOutside >> 20}, the far towns' {game.WorkerHeld >> 20}, C# {GC.GetGCMemoryInfo().TotalCommittedBytes >> 20}), {world.Count} meshes, gaps {heard?.Gaps ?? 0}"); }
        async System.Threading.Tasks.Task For(string what, double secs) { double t = GameThread.Now; while (GameThread.Now - t < secs && !game.Failed) { Look(what); await Next(); } } int none = 0; async System.Threading.Tasks.Task Until(string what, System.Threading.Tasks.Task<string> done) { while (!done.IsCompleted && !game.Failed) { Look(what); await Next(); } if (!game.Failed && await done == null) { none++; GD.Print("  nothing came of: " + what); await For("standing", 5); } }
        while (T() < minutes && !game.Failed)
        {
            if (city < towns.Length && T() >= minutes * city / towns.Length) { if (third.Count > 0) { third.Sort(); said.Add($"{towns[city - 1]}: steps {At(third, .5):F1} ms in the middle, 99 in 100 {At(third, .99):F1}, longest {third[^1]:F0}"); third.Clear(); } if (!hud.Title.Open) { game.Asks.Enqueue(a => a.key("Escape", true)); game.Asks.Enqueue(a => a.key("Escape", false)); await Wait(.5); game.Asks.Enqueue(a => a.press("gTitle", -1)); } string s = towns[city++]; game.Asks.Enqueue(a => a.seed(s, true)); await For("a new city", 25); while (game.Times.TryDequeue(out _)) { } }
            if (turn % 4 is 0 or 2 && steps[^1].H[28] < 0) { game.Asks.Enqueue(a => a.car()); await For("into a car", 5); game.Asks.Enqueue(a => a.key("KeyE", true)); await Wait(.2); game.Asks.Enqueue(a => a.key("KeyE", false)); await For("into a car", 4); if (steps[^1].H[28] < 0) GD.Print("  no car: turn " + turn); }
            switch (turn++ % 4)
            {
                case 0: { string w = null; game.Asks.Enqueue(a => { try { w = (string)a.drive(180); } catch (Exception e) { w = e.Message; } }); while (w == null) await Next(); GD.Print("  drive: " + w); await For("driving", 183); break; }
                case 1: await Until("walking", StartWalkAsync(150)); break; case 2: await Until("far away", StartJourneyAsync(20, 400, 1)); break; case 3: await Until("by train", Ride()); break;
            }
        }
        third.Sort(); if (third.Count > 0) said.Add($"{towns[Math.Max(0, city - 1)]}: steps {At(third, .5):F1} ms in the middle, 99 in 100 {At(third, .99):F1}, longest {third[^1]:F0}"); GD.Print($"{T():F0} minutes, {city} cities, {turn} turns, {none} of them nothing: {most:F0} MB at most, gaps {heard?.Gaps ?? 0}\n" + string.Join("\n", said)); GetTree().Quit(game.Failed || most > 4096 || city < towns.Length || none > turn / 3 ? 1 : 0);
    }
    /// `--cities`: from the start to the title, from PLAY to the city, and six cities one after another: how long each takes, and the memory.
    async void Cities()
    {
        static double Since() => (DateTime.Now - System.Diagnostics.Process.GetCurrentProcess().StartTime).TotalSeconds; double shown = Since(); while (!game.Running && !game.Failed) await Next(); while (steps.Count == 0 && !game.Failed) await Next(); GD.Print($"the title after {shown:F1} s, a city to choose after {Since():F1}"); var mem = new List<long>(); bool ok = true;
        async System.Threading.Tasks.Task There() { double t = GameThread.Now; await Steps(60); while (!game.Failed && (steps[^1].H[31] > 12 || game.Ops.Count > 4) && GameThread.Now - t < 60) await Next(); }
        double t0 = GameThread.Now; game.Asks.Enqueue(a => a.press("startButton", -1)); await There(); GD.Print($"from PLAY to the city {GameThread.Now - t0:F1} s"); async System.Threading.Tasks.Task Say(string s, double secs) { await Wait(20); long all = System.Environment.WorkingSet >> 20; mem.Add(all); GD.Print($"{s}: {secs:F1} s, {all} MB in all, the game's engine {game.HeapHeld >> 20} + {game.HeapOutside >> 20}, the far towns' {game.WorkerHeld >> 20}, C# {GC.GetGCMemoryInfo().TotalCommittedBytes >> 20}, {world.Count} meshes"); }
        await Say("the first", 0); foreach (var s in new[] { "alder-point-7", "cobalt-harbor-19", "juniper-mile-3", "alder-point-7", "cobalt-harbor-19", "juniper-mile-3" }) { t0 = GameThread.Now; game.Asks.Enqueue(a => a.key("Escape", true)); game.Asks.Enqueue(a => a.key("Escape", false)); await Wait(.3); if (!hud.Pause.Open) { ok = false; GD.PushError("no pause"); } game.Asks.Enqueue(a => a.press("gTitle", -1)); game.Asks.Enqueue(a => a.seed(s, true)); await Wait(1); await There(); if (hud.Title.Open || game.Failed) { ok = false; GD.PushError("the title stays: " + s); } await Say(s, GameThread.Now - t0); }
        if (mem[^1] > mem[3] * 1.2 + 100) { ok = false; GD.PushError("the memory grows with each city"); } GetTree().Quit(ok && !game.Failed ? 0 : 1);
    }
    /// The map worked with a real mouse and real keys, through the window: opened, zoomed, dragged, a place of the list, its route, a pin, closed.
    async System.Threading.Tasks.Task<string> MapUsed(Action<InputEvent> push)
    {
        double[] at = null; async System.Threading.Tasks.Task Look(int n = 4) { await Steps(n); at = null; game.Asks.Enqueue(a => at = ((string)a.mapSays()).Split(' ').Select(v => double.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray()); while (at == null) await Next(); await Next(); }
        void Press(Key k) { push(new InputEventKey { PhysicalKeycode = k, Keycode = k, Pressed = true }); push(new InputEventKey { PhysicalKeycode = k, Keycode = k }); } void Hand(Vector2 p, MouseButton b, bool down) => push(new InputEventMouseButton { Position = p, GlobalPosition = p, ButtonIndex = b, Pressed = down }); void Click(Vector2 p, MouseButton b = MouseButton.Left) { push(new InputEventMouseMotion { Position = p, GlobalPosition = p }); Hand(p, b, true); Hand(p, b, false); }
        var mid = hud.Map.Size / 2 - new Vector2(100, 0); Press(Key.N); await Look(40); if (at[0] < 1 || !hud.MapOpen) return "it doesn't open"; double s = at[3]; hud.Map.Took();
        Click(mid, MouseButton.WheelUp); await Look(); if (at[3] <= s) return $"the wheel does nothing at {mid} of {hud.Map.Size}: {at[3]} after {s}, under the pointer {GetViewport().GuiGetHoveredControl()?.GetPath()}"; double x = at[1], y = at[2]; Hand(mid, MouseButton.Left, true); for (int i = 1; i <= 20; i++) { var p = mid + new Vector2(5 * i, 3 * i); push(new InputEventMouseMotion { Position = p, GlobalPosition = p }); await Steps(1); } Hand(mid + new Vector2(100, 60), MouseButton.Left, false); await Look(); if (Math.Abs((x - at[1]) * at[3] - 100) > 2 || Math.Abs((y - at[2]) * at[3] - 60) > 2) return $"dragged by 100, 60 it moves by {(x - at[1]) * at[3]:F0}, {(y - at[2]) * at[3]:F0}"; string took = hud.Map.Took();
        Click(hud.Map.Row(1)); await Look(); if (at[4] > 1e8) return "a line of the list does nothing"; if (hud.Map.Knob("SET GPS ROUTE") is not { } set) return "no button for the route"; Click(set); await Look(); if (at[5] != at[4]) return "no route"; Click(mid + new Vector2(80, 40), MouseButton.Right); await Look(); if (Math.Abs((at[5] - at[1]) * at[3] - (mid.X + 80 - hud.Map.Size.X / 2)) > 3) return "the pin is elsewhere"; if (hud.Map.Knob("CLEAR GPS") is not { } clear) return "no button to clear"; Click(clear); await Look(); if (at[5] < 1e8) return "it isn't cleared";
        Press(Key.Escape); await Look(); if (at[0] > 0 || hud.MapOpen) return "it doesn't close";
        Press(Key.J); await Look(); if (hud.Menu.Knob("GARAGE") is not { } g || !hud.Menu.Open) return "the journal doesn't open"; await Steps(12); Click(hud.Menu.Knob("GARAGE").Value); await Look(); await Next(); if (hud.Menu.Knob("BACK") is not { } back) return "the journal: a press on GARAGE does nothing"; Press(Key.Escape); await Look(); Press(Key.J); await Look(); if (hud.Page) return "the journal doesn't close";
        GD.Print($"the map by mouse: ok; dragged, it is {took}"); return null;
    }
    async void Check()
    {
        foreach (var (card, want) in new[] { ("NVIDIA GeForce RTX 3080 Ti", "high"), ("NVIDIA GeForce RTX 4070", "high"), ("NVIDIA GeForce RTX 3050 Laptop GPU", "medium"), ("NVIDIA GeForce GTX 1660 SUPER", "medium"), ("NVIDIA GeForce GTX 1060 6GB", "medium"), ("NVIDIA GeForce GTX 750 Ti", "low"), ("AMD Radeon RX 6800 XT", "high"), ("AMD Radeon RX 580 Series", "medium"), ("AMD Radeon RX 6500 XT", "medium"),
            ("AMD Radeon RX Vega 11 Graphics", "low"), ("AMD Radeon Graphics (RADV RENOIR)", "low"), ("Intel(R) HD Graphics 4600", "low"), ("Intel(R) UHD Graphics 630", "low"), ("Intel(R) Arc(TM) A770 Graphics", "medium"), ("llvmpipe (LLVM 20)", "low"), ("Something New", "medium") })
            if (Quality.For(card) != want) { GD.PushError($"{card} gets {Quality.For(card)}, not {want}"); GetTree().Quit(1); return; }
        foreach (var l in Quality.Names) { Use(Quality.Of(l)); await Next(); } Use(Quality.Of(level));
        await Settle(250); var h = steps[^1].H; GD.Print($"settled: {world.Count} meshes here, {h[32]:F0} there, {game.Ops.Count} waiting"); GetWindow().Size = new Vector2I(1280, 720); await Steps(4); if (await MapUsed(e => GetViewport().PushInput(e, true)) is { } wrong) { GD.PushError("the map: " + wrong); GetTree().Quit(1); return; } await GetIn(); bool car = steps[^1].H[28] >= 0; game.Asks.Enqueue(a => GD.Print("drive: " + (string)a.drive(20))); int most = 0; while (steps[^1].H[34] < 0 && !game.Failed) await Next();
        while (steps[^1].H[34] >= 0 && !game.Failed) { most = Math.Max(most, world.Count); await Next(); } await Settle(200); GD.Print($"after the drive: {world.Count} meshes, most {most}, in a car {car}"); GetTree().Quit(game.Failed || !car || most > 4000 ? 1 : 0);
    }
}
