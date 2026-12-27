using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Godot;

namespace PortMeridian;

/// Port Meridian, stage 0: Free Roam, played from the browser version's own rules, drawn by Godot.
/// Options, after `--`: --seed=name  --far or --normal (how far you see and detail reaches; without it the game chooses by the graphics card, as in the browser)  --fps (no vsync)  --at=x,y (with --shots: the town nearest to there, in the game's 0.1 m units)
///   --shots=folder (pictures, then quit; with --part=start, town, roof or roll only those)  --drive=seconds (the F9 drive once, its numbers, then quit)  --check (no pictures: does it all add up?)
public partial class Main : Node3D
{
    GameThread game; World world; Camera3D cam; DirectionalLight3D sun; Godot.Environment env; ShaderMaterial sky; Label text, title; readonly List<SpotLight3D> spots = []; readonly List<OmniLight3D> omnis = [];
    readonly List<Step> steps = []; Step shown; double delay = .035; bool f3 = true; string note = ""; double noteUntil; readonly Dictionary<string, string> opt = [];
    static readonly Dictionary<Key, string> Codes = [];

    public override void _Ready()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        foreach (var a in OS.GetCmdlineUserArgs()) { var p = a.TrimStart('-').Split('=', 2); opt[p[0]] = p.Length > 1 ? p[1] : ""; }
        for (var k = Key.A; k <= Key.Z; k++) Codes[k] = "Key" + (char)k; for (var k = Key.Key0; k <= Key.Key9; k++) Codes[k] = "Digit" + (char)k;
        foreach (var (k, c) in new[] { (Key.Space, "Space"), (Key.Shift, "ShiftLeft"), (Key.Ctrl, "ControlLeft"), (Key.Up, "ArrowUp"), (Key.Down, "ArrowDown"), (Key.Left, "ArrowLeft"), (Key.Right, "ArrowRight") }) Codes[k] = c;

        string data = ProjectSettings.GlobalizePath("res://data"); if (!OS.HasFeature("editor")) data = Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "data");
        cam = new Camera3D { KeepAspect = Camera3D.KeepAspectEnum.Height, Current = true }; AddChild(cam);
        sun = new DirectionalLight3D { ShadowEnabled = true, DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits, DirectionalShadowMaxDistance = 500, DirectionalShadowBlendSplits = true, ShadowBias = .06f, ShadowNormalBias = 1.2f, LightAngularDistance = .4f }; AddChild(sun);
        sky = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sky.gdshader") };
        env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky, RadianceSize = Sky.RadianceSizeEnum.Size128, ProcessMode = Sky.ProcessModeEnum.Incremental }, AmbientLightSource = Godot.Environment.AmbientSource.Color, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Linear, FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth, FogSkyAffect = 0, FogDepthCurve = .75f, SsaoEnabled = true, SsaoRadius = 1.4f, SsaoIntensity = 1.6f, GlowEnabled = true, GlowIntensity = .5f, GlowBloom = 0, GlowHdrThreshold = 1.1f };
        AddChild(new WorldEnvironment { Environment = env });
        for (int i = 0; i < Spots; i++) { var l = new SpotLight3D { Visible = false }; AddChild(l); spots.Add(l); } for (int i = 0; i < 24; i++) { var l = new OmniLight3D { Visible = false }; AddChild(l); omnis.Add(l); }
        var ui = new CanvasLayer(); AddChild(ui); text = new Label { Position = new(14, 10) }; text.AddThemeFontSizeOverride("font_size", 13); text.AddThemeConstantOverride("outline_size", 5); text.AddThemeColorOverride("font_outline_color", new Color(0, 0, 0, .8f)); ui.AddChild(text);
        title = new Label { Position = new(14, 40) }; title.AddThemeFontSizeOverride("font_size", 26); ui.AddChild(title);
        if (opt.ContainsKey("fps")) DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        game = new GameThread(data, opt.GetValueOrDefault("seed", "harbor-falcon-42"), opt.ContainsKey("far") ? "far" : opt.ContainsKey("normal") ? "normal" : null, RenderingServer.GetVideoAdapterName(), Spots); world = new World(GetWorld3D().Scenario);
        if (opt.ContainsKey("shots") || opt.ContainsKey("check")) { game.FixedStep = 1 / 60.0; RenderingServer.RenderLoopEnabled = false; }   // nothing is drawn but the pictures: without a graphics card that is most of the time
        if (RenderingServer.GetVideoAdapterName().Contains("llvmpipe")) { GetViewport().Msaa3D = Viewport.Msaa.Disabled; RenderingServer.DirectionalShadowAtlasSetSize(2048, false); env.SsaoEnabled = env.GlowEnabled = false; }   // drawn by the processor
        Resized(); GetWindow().SizeChanged += Resized; game.Start();
        if (opt.ContainsKey("shots")) Shots(opt["shots"]); else if (opt.ContainsKey("check")) Check(); else if (opt.TryGetValue("drive", out var d)) AutoDrive(double.Parse(d));
    }
    void Resized() { var s = GetWindow().Size; game.Asks.Enqueue(a => a.resize(s.X, s.Y)); }
    public override void _ExitTree() { game.Join(); world.Clear(); }

    // ---- the game's state on the screen
    readonly List<float> frames = []; double lastFrame; double prepMs, takeMs;
    public override void _Process(double delta)
    {
        double now = GameThread.Now; if (lastFrame > 0) { frames.Add((float)((now - lastFrame) * 1000)); if (frames.Count > 4000) frames.RemoveRange(0, 2000); log?.Frame((float)((now - lastFrame) * 1000), this); } lastFrame = now;
        if (!game.Running || game.Failed) { title.Text = game.Failed ? game.Status : "PORT MERIDIAN\n" + game.Status + "..."; if (!game.Running) return; } else title.Text = "";
        if (!world.Ready) world.Setup(game.Textures, game);
        Input_(); double t0 = GameThread.Now; world.Take(game, busy ? 200 : 2.5); double t1 = GameThread.Now;
        while (game.Steps.TryDequeue(out var s)) { steps.Add(s); double late = now - s.Time + 1 / 60.0; delay = late > delay ? delay + (late - delay) * .25 : delay + (late - delay) * .01; }
        delay = Math.Clamp(delay, .018, .12);
        while (steps.Count > 40) { game.Spare.Enqueue(steps[0]); steps.RemoveAt(0); }
        if (steps.Count > 0) Draw(now); double t2 = GameThread.Now;
        takeMs += (t1 - t0) * 1000 * .05 - takeMs * .05; prepMs += (t2 - t1) * 1000 * .05 - prepMs * .05; Readout();
    }
    const int Spots = 128;     // lights at once; at VIEW DISTANCE: FAR the game has up to 240, the nearest are taken
    bool busy;     // pictures: take every mesh that is ready
    void Draw(double now)
    {
        // meshes come and go in the order the game says, so a step's list of them counts from when all before it are in
        int k = steps.Count - 1; while (k >= 0 && steps[k].Ops > world.Applied) k--; if (k >= 0 && steps[k] != shown) { shown = steps[k]; world.Show(shown); }
        int i = steps.Count - 1; double at = game.FixedStep > 0 ? double.MaxValue : now - delay; while (i > 0 && steps[i].Time > at) i--;
        var a = steps[i]; var b = steps[Math.Min(i + 1, steps.Count - 1)]; float t = b == a ? 1 : (float)Math.Clamp((at - a.Time) / Math.Max(1e-6, b.Time - a.Time), 0, 1);
        for (int q = 0; q < i - 1 && steps.Count > 3 && steps[0] != shown; q++) { game.Spare.Enqueue(steps[0]); steps.RemoveAt(0); }
        world.Origin(b.Ox, b.Oy); world.Parts(a, b, t); world.Loose(b); Camera(a, b, t); Light(b, a, t);
    }
    static double Mix(double a, double b, double t) => a + (b - a) * t;
    void Camera(Step a, Step b, float t)
    {
        var A = a.H; var B = b.H; if (Math.Abs(A[3] - B[3]) + Math.Abs(A[4] - B[4]) > 400) A = B;
        double x = Mix(A[3], B[3], t), y = Mix(A[4], B[4], t), z = Mix(A[5], B[5], t), yaw = A[6] + Math.IEEERemainder(B[6] - A[6], Math.Tau) * t, pitch = Mix(A[7], B[7], t), roll = Mix(A[8], B[8], t), focal = Mix(A[9], B[9], t);
        var f = new Vector3((float)(Math.Cos(yaw) * Math.Cos(pitch)), (float)Math.Sin(pitch), (float)(Math.Sin(yaw) * Math.Cos(pitch))); var r = new Vector3((float)-Math.Sin(yaw), 0, (float)Math.Cos(yaw)); var u = r.Cross(f); if (roll != 0) { r = r.Rotated(f, (float)roll); u = u.Rotated(f, (float)roll); }
        var p = new Vector3((float)((x - b.Ox) * .1), (float)(z * .1), (float)((y - b.Oy) * .1)); cam.Transform = new Transform3D(new Basis(r, u, -f), p);
        const float near = .25f; float h = (float)(near / focal); cam.SetFrustum(h, new Vector2(0, (float)((B[10] - .5) * h)), near, 7000);   // the horizon stands above the middle, as in the browser
        world.Look(p, (float)B[23], new Vector2((float)((B[43] - b.Ox) * .1), (float)((B[44] - b.Oy) * .1)), (float)(focal * GetWindow().Size.Y), (float)B[52], new Vector3((float)B[45], (float)B[46], (float)B[47]));
    }
    Vector3 lastHor;
    void Light(Step b, Step a, float t)
    {
        var h = b.H; var s = new Vector3((float)h[11], (float)h[13], (float)h[12]); float day = (float)h[14], night = (float)h[15], dusk = (float)h[16], shade = (float)h[27]; bool up = s.Y > -.02f;
        Vector3 C(int i) { double k = Math.Max(h[17], Math.Max(h[18], Math.Max(h[19], Math.Max(h[20], Math.Max(h[21], h[22]))))) > 1.5 ? 1 / 255.0 : 1; return new((float)(h[i] * k), (float)(h[i + 1] * k), (float)(h[i + 2] * k)); }
        var hor = C(17); var top = C(20); static Color Lin(Vector3 c) => new Color(c.X, c.Y, c.Z).SrgbToLinear();
        var d = up ? s : -s; if (Math.Abs(d.Y) < .03f) d.Y = .03f; sun.LookAtFromPosition(Vector3.Zero, -d.Normalized(), Math.Abs(d.Y) > .99f ? Vector3.Right : Vector3.Up);
        // as in the browser: a surface in the sun shows about its own colour, and all of it goes with the time of day (there worked out in screen colours, here in light)
        var all = Lin(new((float)h[45], (float)h[46], (float)h[47])); float amb = MathF.Pow((float)h[48], 2.2f), lit = MathF.Pow((float)(h[48] + h[49]), 2.2f);
        sun.LightEnergy = (lit - amb) * 1.35f; sun.LightColor = all * (up ? new Color(1.04f, 1, .9f - .14f * dusk) : new Color(.86f, .93f, 1.1f)); env.AmbientLightColor = all * new Color(.94f, .98f, 1.06f); env.AmbientLightEnergy = amb * (1 + 2.2f * night);
        env.FogLightColor = new Color(hor.X, hor.Y, hor.Z); env.FogDepthBegin = (float)h[25] * .1f; env.FogDepthEnd = (float)h[26] * .1f; env.FogLightEnergy = 1; env.FogSunScatter = 0; env.FogDensity = 1;
        if ((hor - lastHor).Length() > .002f || lastHor == default) { lastHor = hor; sky.SetShaderParameter("hor", hor); sky.SetShaderParameter("top", top); sky.SetShaderParameter("sun_dir", s.Normalized()); sky.SetShaderParameter("stars", night); sky.SetShaderParameter("day", day); }
        int ns = 0, no = 0; const int L = GameThread.LightFloats; float sx = (float)(a.Ox - b.Ox), sy = (float)(a.Oy - b.Oy);
        for (int i = 0; i < b.Nl; i += L)
        {
            var q = b.Lights.AsSpan(i, L); float x = q[0], y = q[1]; if (i < a.Nl) { var w = a.Lights.AsSpan(i, L); if (MathF.Abs(w[0] + sx - x) + MathF.Abs(w[1] + sy - y) < 60) { x = Mathf.Lerp(w[0] + sx, x, t); y = Mathf.Lerp(w[1] + sy, y, t); } }
            Light3D l; float most = Math.Max(q[4], Math.Max(q[5], q[6])); if (most < .004f) continue;
            if (q[11] > -1.5f) { if (ns >= spots.Count) continue; var o = spots[ns++]; o.SpotRange = q[3] * .1f; o.SpotAttenuation = 1.1f; o.SpotAngle = Mathf.RadToDeg(MathF.Acos(Math.Clamp(q[11], -.05f, 1))) * 1.05f; o.SpotAngleAttenuation = .8f; var dir = new Vector3(q[8], q[10], q[9]).Normalized(); o.Basis = Basis.LookingAt(dir, MathF.Abs(dir.Y) > .98f ? Vector3.Right : Vector3.Up); l = o; }
            else { if (no >= omnis.Count) continue; var o = omnis[no++]; o.OmniRange = q[3] * .1f; o.OmniAttenuation = 1.1f; l = o; }
            l.Position = new Vector3(x * .1f, q[2] * .1f, y * .1f); l.LightColor = new Color(q[4] / most, q[5] / most, q[6] / most); l.LightEnergy = most * 5; l.LightSpecular = .4f; l.Visible = true;
        }
        for (; ns < spots.Count; ns++) spots[ns].Visible = false; for (; no < omnis.Count; no++) omnis[no].Visible = false;
    }

    // ---- input
    double lookX, lookY;
    void Input_()
    {
        lock (game.Lock)
        {
            game.LookX += lookX; game.LookY += lookY; lookX = lookY = 0; var pads = Godot.Input.GetConnectedJoypads(); game.PadOn = pads.Count > 0; if (!game.PadOn) return; int j = pads[0];
            JoyButton[] map = [JoyButton.A, JoyButton.B, JoyButton.X, JoyButton.Y, JoyButton.LeftShoulder, JoyButton.RightShoulder, JoyButton.Invalid, JoyButton.Invalid, JoyButton.Back, JoyButton.Start, JoyButton.LeftStick, JoyButton.RightStick, JoyButton.DpadUp, JoyButton.DpadDown, JoyButton.DpadLeft, JoyButton.DpadRight, JoyButton.Guide];
            for (int i = 0; i < 17; i++) game.PadButtons[i] = i is 6 or 7 ? Math.Max(0, Godot.Input.GetJoyAxis(j, i == 6 ? JoyAxis.TriggerLeft : JoyAxis.TriggerRight)) : Godot.Input.IsJoyButtonPressed(j, map[i]) ? 1 : 0;
            for (int i = 0; i < 4; i++) game.PadAxes[i] = Godot.Input.GetJoyAxis(j, (JoyAxis)i);
        }
    }
    public override void _Input(InputEvent e)
    {
        if (e is InputEventMouseMotion m && Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Captured) { lookX += m.Relative.X; lookY += m.Relative.Y; }
        else if (e is InputEventMouseButton { Pressed: true }) Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Captured;
        else if (e is InputEventKey { Echo: false } k)
        {
            if (k.Pressed) switch (k.PhysicalKeycode)
                {
                    case Key.Escape: if (Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Captured) Godot.Input.MouseMode = Godot.Input.MouseModeEnum.Visible; else GetTree().Quit(); return;
                    case Key.F3: f3 = !f3; return;
                    case Key.F9: StartDrive(180); return;
                    case Key.F10: game.Asks.Enqueue(a => a.clock(steps.Count > 0 && steps[^1].H[14] > .5 ? 22 * 60 : 13 * 60)); return;
                    case Key.F11: DisplayServer.WindowSetMode(DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen); return;
                    // the browser version's own screens aren't drawn here, and would hold the game while they are open
                    case Key.J: case Key.N: case Key.Tab: case Key.P: case Key.M: Say("not in stage 0"); return;
                }
            if (Codes.TryGetValue(k.PhysicalKeycode, out var code)) { bool down = k.Pressed; game.Asks.Enqueue(a => a.key(code, down)); }
        }
    }
    void Say(string s) { note = s; noteUntil = GameThread.Now + 8; }

    // ---- the readout, and the drive that measures (F9)
    static float At(List<float> sorted, double q) => sorted.Count == 0 ? 0 : sorted[Math.Min(sorted.Count - 1, (int)(sorted.Count * q))];
    double textAt; string body = "";
    void Readout()
    {
        double now = GameThread.Now; if (now < textAt || steps.Count == 0) return; textAt = now + .25; var h = steps[^1].H; var sb = new StringBuilder(); string msg = now < noteUntil ? note + "\n" : "";
        if (h[28] >= 0) sb.Append($"{h[28] / 10 * 3.6:F0} km/h   "); else sb.Append("E: get in   ");
        sb.Append("F3 numbers · F9 test drive · F10 day or night · F11 full screen · Esc\n").Append(msg); if (h[34] >= 0) sb.Append($"test drive {h[34] * 100:F0}%\n");
        if (f3)
        {
            var f = frames.TakeLast(240).Order().ToList(); var g = game.Times.TakeLast(240).Order().ToList();
            sb.Append($"{(f.Count > 0 ? 1000 / f.Average() : 0):F0} fps   frame: middle {At(f, .5):F1} ms, 99% {At(f, .99):F1}, longest {At(f, 1):F1}   (new meshes {takeMs:F2}, state {prepMs:F2})\n");
            sb.Append($"game's steps: middle {At(g, .5):F1} ms, 99% {At(g, .99):F1}, longest {At(g, 1):F1}   behind {delay * 1000:F0} ms\n");
            sb.Append($"{world.Count} meshes, {world.Triangles / 1000} thousand triangles, {world.DrawnParts} vehicle parts   to come {h[31]:F0} + {game.Ops.Count}\n");
            sb.Append($"game's memory {game.HeapBytes >> 20} MB, all {System.Environment.WorkingSet >> 20} MB   {RenderingServer.GetVideoAdapterName()}");
        }
        text.Text = body = sb.ToString();
    }
    sealed class Log
    {
        readonly StringBuilder csv = new("ms,share,step_ms,meshes,to_come\n"); public readonly List<float> F = [], G = []; public double Heap, All; int gen = GC.CollectionCount(2);
        public void Frame(float ms, Main m) { var h = m.steps.Count > 0 ? m.steps[^1].H : null; if (h == null) return; F.Add(ms); csv.Append($"{ms:F2},{h[34]:F3},{h[42]:F2},{m.world.Count},{h[31]:F0}\n"); Heap = Math.Max(Heap, m.game.HeapBytes); All = Math.Max(All, System.Environment.WorkingSet); }
        public string End(Main m, string way)
        {
            var f = F.Order().ToList(); var g = G.Order().ToList(); bool ok(double v, double lim) => v <= lim; string mark(bool b) => b ? "yes" : "NO"; var size = m.GetWindow().Size;
            var s = $"Port Meridian, stage 0: the test drive\n{DateTime.Now:yyyy-MM-dd HH:mm}   {RenderingServer.GetVideoAdapterName()}   {OS.GetProcessorName()}   {size.X} x {size.Y}   detail {(m.game.View > 1 ? "far" : "normal")}\n{way}\n\n"
                + $"frames {f.Count}, {1000 / f.Average():F0} a second\nframe ms: middle {At(f, .5):F1}, 99 in 100 {At(f, .99):F1}, longest {At(f, 1):F1}\nstep ms:  middle {At(g, .5):F1}, 99 in 100 {At(g, .99):F1}, longest {At(g, 1):F1}\nmemory: the game's {Heap / 1048576:F0} MB, all {All / 1048576:F0} MB\n\n"
                + $"99 frames in 100 within 16.7 ms: {mark(ok(At(f, .99), 16.9))}\nno frame over 33 ms: {mark(ok(At(f, 1), 33.4))}\n99 steps in 100 within 16.7 ms: {mark(ok(At(g, .99), 16.7))}\nno step over 50 ms: {mark(ok(At(g, 1), 50))}\nunder 4 GB in all: {mark(All < 4L << 30)}\n";
            var longs = m.game.Longs.ToArray().OrderDescending().ToList(); int over = G.Count(v => v > 50);
            string more = $"\nsteps over 50 ms: {over}. Those over 40 ms, how far along the way and what they were doing:\n" + string.Join("\n", longs) + "\n";
            string dir = ProjectSettings.GlobalizePath("user://"), name = $"drive-{DateTime.Now:yyyyMMdd-HHmmss}"; File.WriteAllText(Path.Combine(dir, name + ".txt"), s + more); File.WriteAllText(Path.Combine(dir, name + ".csv"), csv.ToString()); return s + "\nwritten to " + Path.Combine(dir, name + ".txt");
        }
    }
    Log log; string way = "";
    async System.Threading.Tasks.Task<string> StartDriveAsync(double seconds)
    {
        if (log != null || steps.Count == 0) return null;
        if (steps[^1].H[28] < 0) { game.Asks.Enqueue(a => a.key("KeyE", true)); await Wait(.2); game.Asks.Enqueue(a => a.key("KeyE", false)); await Wait(2); }   // on foot: into the car beside you
        var said = new System.Threading.Tasks.TaskCompletionSource<string>(); game.Asks.Enqueue(a => { try { said.SetResult((string)a.drive(seconds)); } catch (Exception e) { said.SetResult(e.Message); } });
        while (!said.Task.IsCompleted) await Next(); way = said.Task.Result; Say(way); if (!way.Contains("km in")) return null;
        await Wait(.5); game.Times.Clear(); game.Longs.Clear(); log = new Log(); while (steps[^1].H[34] >= 0) { while (game.Times.TryDequeue(out var ms)) log.G.Add(ms); await Next(); }
        var s = log.End(this, way); log = null; GD.Print(s); Say(s); noteUntil = GameThread.Now + 60; return s;
    }
    async void StartDrive(double seconds) => await StartDriveAsync(seconds);

    // ---- without anybody at the keys
    SignalAwaiter Next() => ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    async System.Threading.Tasks.Task Wait(double s) { double t = GameThread.Now + s; while (GameThread.Now < t) await Next(); }
    async System.Threading.Tasks.Task Settle(int least = 60) { busy = true; while (steps.Count == 0) { if (game.Failed) { GetTree().Quit(1); return; } await Next(); } double from = steps[^1].H[0]; while (!game.Failed && Tell() && (steps[^1].H[0] < from + least || steps[^1].H[31] > 0 && steps[^1].H[0] < from + 1500 || game.Ops.Count > 5)) await Next(); }
    async System.Threading.Tasks.Task Steps(int n) { double from = steps[^1].H[0]; while (!game.Failed && steps[^1].H[0] < from + n) await Next(); }
    double toldAt; bool Tell() { if (GameThread.Now > toldAt + 5) { toldAt = GameThread.Now; var h = steps[^1].H; GD.Print($"  {toldAt:F0} s: step {h[0]:F0}, {h[42]:F1} ms, to come {h[31]:F0} + {game.Ops.Count}, {world.Count} meshes, frame {(frames.Count > 9 ? frames.TakeLast(9).Average() : 0):F1} ms (meshes {takeMs:F1}, state {prepMs:F1})"); } return true; }
    async System.Threading.Tasks.Task GetIn() { game.Asks.Enqueue(a => a.key("KeyE", true)); await Settle(6); game.Asks.Enqueue(a => a.key("KeyE", false)); await Settle(120); }
    async void AutoDrive(double seconds) { await Settle(120); busy = false; await Wait(1); var s = await StartDriveAsync(seconds); GetTree().Quit(s == null ? 1 : 0); }
    async void Shots(string dir)
    {
        Directory.CreateDirectory(dir);
        async System.Threading.Tasks.Task Shot(string name) { text.Visible = false; double t0 = GameThread.Now; for (int i = 0; i < 4; i++) { RenderingServer.RenderLoopEnabled = i > 1; await Next(); } await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw); GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir, name + ".png")); RenderingServer.RenderLoopEnabled = false; var h = steps[^1].H; GD.Print($"{name} ({GameThread.Now - t0:F1} s): {world.Count} meshes, {world.Triangles} triangles, {world.DrawnParts} parts, {steps[^1].Nl / GameThread.LightFloats} lights, at {h[29]:F0}, {h[30]:F0}"); }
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
        GetTree().Quit();
    }
    async void Check()
    {
        await Settle(250); var h = steps[^1].H; GD.Print($"settled: {world.Count} meshes here, {h[32]:F0} there, {game.Ops.Count} waiting"); await GetIn(); bool car = steps[^1].H[28] >= 0; game.Asks.Enqueue(a => GD.Print("drive: " + (string)a.drive(20))); int most = 0; while (steps[^1].H[34] < 0 && !game.Failed) await Next();
        while (steps[^1].H[34] >= 0 && !game.Failed) { most = Math.Max(most, world.Count); await Next(); } await Settle(200); GD.Print($"after the drive: {world.Count} meshes, most {most}, in a car {car}"); GetTree().Quit(game.Failed || !car || most > 4000 ? 1 : 0);
    }
}
