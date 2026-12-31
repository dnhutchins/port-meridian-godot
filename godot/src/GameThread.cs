using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Microsoft.ClearScript;
using Microsoft.ClearScript.JavaScript;
using Microsoft.ClearScript.V8;

namespace PortMeridian;

/// What one step of the game left behind: everything Godot needs to draw it (host/src/loop.js writes it).
public sealed class Step
{
    public double[] H = new double[248];
    public float[] Meshes = [], Draws = [], Lights = [], Solid = [], Clear = [];     // the last two: triangles that are new every step
    public float[] People = []; public int[] Wear = [], Groups = [];
    public int Nm, Nd, Ng, Nl, Ns, Nc, Np, Nw, Ops;
    public double Time;     // when the step began, on Clock
    public double Ox => H[1];
    public double Oy => H[2];
}

/// A mesh to be made or taken away. They are done in the order the game asked for them.
public sealed class Op
{
    public int Id, Kind;            // Kind: 0 ground, 1 buildings, 2 props, 3 a layer, 4 a room, 9 trees, 10 a far town's blocks, 11 its lamps, -1 take away, 100 a model, 101 a part of one, 102 a part of a person
    public double Ox, Oy;
    public Task<Built> Work;
    public int Model, First, Count, Shape;
}

/// Three threads that turn the game's bytes into Godot's arrays. Not the pool's: it has one for every core, and each keeps its spare arrays.
static class Builders
{
    static readonly System.Collections.Concurrent.BlockingCollection<Action> work = [];
    static Builders() { for (int i = 0; i < 3; i++) new Thread(() => { foreach (var a in work.GetConsumingEnumerable()) a(); }) { IsBackground = true, Name = "builder " + i, Priority = ThreadPriority.BelowNormal }.Start(); }
    public static Task<T> Run<T>(Func<T> f) { var t = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously); work.Add(() => { try { t.SetResult(f()); } catch (Exception e) { t.SetException(e); } }); return t.Task; }
}
public sealed class Built { public Godot.Collections.Array Opaque, Lifted, Trans; public float[] Trees; public int[] TreeCounts; public ModelData Model; public int Triangles; public float[] Rows; public Aabb Box; }
public sealed class ModelData { public byte[] V; public int[] I; }

/// The game itself: the browser version's JavaScript in V8, on a thread of its own, 60 steps a second.
public sealed class GameThread
{
    public const int PersonFloats = 284, DrawFloats = 22, MeshFloats = 5, LightFloats = 14, LooseFloats = 20;
    public static readonly Stopwatch Clock = Stopwatch.StartNew();
    public static double Now => Clock.Elapsed.TotalSeconds;

    public readonly ConcurrentQueue<Op> Ops = new();
    public readonly ConcurrentQueue<Step> Steps = new();
    public readonly ConcurrentQueue<Step> Spare = new();
    public readonly ConcurrentQueue<Action<dynamic>> Asks = new();   // from Godot's thread, done before the next step
    public readonly ConcurrentQueue<float> Times = new();            // ms of each step, for the readout
    public readonly ConcurrentQueue<string> Longs = new();           // steps over 40 ms and what they were doing, for the drive's report
    public readonly ConcurrentQueue<(string id, int how, string what)> Written = new(); public readonly ConcurrentQueue<(int id, Drawing d)> Pictures = new(); public Drawing RadarNew, OverNew, MapNew; public Marks.List MarksNew;   // for Hud.cs
    public volatile bool Running, Stop, Failed;
    public volatile string Status = "starting";
    public (int size, int layers, byte[] color, byte[] mat) Textures;
    public float View = 1, DeepR = 700, NearR = 1500, GrassLayer = -1;
    public (double x, double y, int n, float[] a, byte[] walls)? Statics;   // the lights that stand still, when the list is new (Lamps.cs takes it)
    public Godot.Vector3[] Tones = []; public float Mixed; public bool Neon;   // the windows' and lamps' colours, as the cartridge's look has them
    public int[] GroundL = [-1, -1, -1, -1, -1, -1, -1], GroundD = new int[7]; public string Data => data;   // the ground's layers (asphalt, concrete, slabs, tiles, rock, grass, gravel), and the fine grain that goes over each
    public Godot.Vector4I FacadeL = new(-1, -1, -1, -1), FacadeP = new(-1, -1, -1, -1), GrainL; public int FacadeN = -99;   // which layers are walls (wall.gdshaderinc)
    public long HeapBytes, HeapHeld, HeapOutside, WorkerHeld;   // what the game's objects take, what V8 holds for them, its arrays outside its heap; the far towns' engine
    public int OpCount;
    public Sound Heard; public Store Saves; public bool Direct = true, ViewAsked = true;
    public double FixedStep;    // over 0: every step is this long, done as fast as it goes (pictures, checks)

    // input, written by Godot's thread
    public readonly object Lock = new();
    public double LookX, LookY;
    public bool PadOn;
    public readonly double[] PadButtons = new double[17], PadAxes = new double[4];

    public readonly Godot.Collections.Array[] Shapes = new Godot.Collections.Array[5];
    readonly string data, seed, view, card; readonly int lights; Thread thread; FarWorker towns;
    public GameThread(string data, string seed, string view, string card, int lights) { this.data = data; this.seed = seed; this.view = view; this.card = card; this.lights = lights; }
    public void Start() { thread = new Thread(Run, 64 << 20) { IsBackground = true, Name = "game" }; thread.Start(); }
    public void Join() { Stop = true; thread?.Join(3000); towns?.End(); }

    // How V8 clears its memory: in pieces between the steps (V8Tasks.cs), when twice what was left the last time is in use, the
    // buffers counted in and not held to a 64 MB limit of their own. PM_V8 tries other flags, PM_SPREAD=0 leaves out the pieces.
    // ClearScript has no setting for flags: this is V8's own function, under its name in the Linux library, and has to come before V8 starts.
    [DllImport("ClearScriptV8.linux-x64.so", EntryPoint = "_ZN2v82V818SetFlagsFromStringEPKc")] static extern void V8Flag([MarshalAs(UnmanagedType.LPUTF8Str)] string flag);
    static V8ScriptEngine engine;   // never taken apart: V8 crashes if that happens while it is clearing memory, and the game only ends with its process

    void Run()
    {
        try
        {
            System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;   // no long pauses of C#'s own
            var limits = new V8RuntimeConstraints { MaxNewSpaceSize = 64, MaxOldSpaceSize = 4096 };
            try { foreach (var f in (System.Environment.GetEnvironmentVariable("PM_V8") ?? "--heap-growing-percent=100 --external-memory-accounted-in-global-limit").Split(' ', StringSplitOptions.RemoveEmptyEntries)) V8Flag(f); } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { GD.PushWarning("V8's flag could not be set; expect long steps: " + e.Message); }
            string spread = System.Environment.GetEnvironmentVariable("PM_SPREAD") ?? "4000"; if (spread != "0") V8Tasks.Install(int.Parse(spread)); GD.Print($"clearing memory in pieces: {V8Tasks.State}");
            var js = engine = new V8ScriptEngine(limits, V8ScriptEngineFlags.AddPerformanceObject) { MaxRuntimeStackUsage = (UIntPtr)(48u << 20) };
            js.AddHostObject("host", new Host(this));
            js.Execute("game.js", File.ReadAllText(Path.Combine(data, "game.js")));
            dynamic api = js.Script.__api;
            Status = "building the city"; api.start(); Status = "running"; Running = true;
            double last = Now - 1 / 60.0; int n = 0; ulong used = 0;
            while (!Stop)
            {
                double now = Now, wait = last + 1 / 60.0 - now;
                if (FixedStep <= 0 && wait > 0) { if (wait > .002) Thread.Sleep((int)((wait - .001) * 1000)); while (Now < last + 1 / 60.0) Thread.SpinWait(50); now = Now; }
                else if (FixedStep > 0) while (Steps.Count > 2 && !Stop) Thread.Sleep(1);
                double dt = FixedStep > 0 ? FixedStep : Math.Clamp(now - last, 1e-4, .1); last = now; stamp = now;
                while (Asks.TryDequeue(out var ask)) ask(api);
                double lx, ly; lock (Lock) { lx = LookX; ly = LookY; LookX = LookY = 0; }
                if (lx != 0 || ly != 0) api.look(lx, ly);
                if (PadOn) lock (Lock) api.pad(true, ToJs(js, PadButtons), ToJs(js, PadAxes));
                api.step(dt);
                V8Tasks.Took = 0; double t1 = Now; if (V8Tasks.Waiting) api.clear(Math.Clamp(13 - (t1 - now) * 1000, 1.5, 5));   // more of it in a short step; never none: kept waiting for 50 ms, V8 finishes in the middle of a step, at twice the cost
                Times.Enqueue((float)((Now - now) * 1000)); while (Times.Count > 20000) Times.TryDequeue(out _);
                var heap = js.GetRuntimeHeapInfo(); ulong use = heap.UsedHeapSize; if (++n % 120 == 0) { HeapBytes = (long)use; HeapHeld = (long)heap.TotalPhysicalSize; HeapOutside = (long)heap.TotalExternalSize; WorkerHeld = towns?.Held ?? 0; }
                double ms = (Now - now) * 1000; var h = at?.H;
                if (ms > 40 && h != null)
                {
                    var why = new (string, double)[] { ("making the world", h[50]), ("the rules", h[51]), ("ground", h[35]), ("props", h[36]), ("buildings", h[37]), ("trees", h[38]), ("layers", h[39]), ("vehicles and people", h[40]), ("lights", h[41]), ("far towns", h[53]) };
                    Array.Sort(why, (p, q) => q.Item2.CompareTo(p.Item2)); bool cleared = used > use + (100u << 20);
                    Longs.Enqueue($"{ms,5:F0} ms at {h[34]:F3}: {(cleared ? $"cleared {(used - use) >> 20} MB of memory ({V8Tasks.Took:F0} ms; the step before it {(t1 - now) * 1000:F0}), " : "")}{why[0].Item1} {why[0].Item2:F0}, {why[1].Item1} {why[1].Item2:F0}"); while (Longs.Count > 2000) Longs.TryDequeue(out _);
                }
                used = use;
            }
        }
        catch (Exception e) { Failed = true; Status = "stopped: " + (e is ScriptEngineException s ? s.ErrorDetails : e.ToString()); GD.PushError(Status); }
    }
    static object ToJs(V8ScriptEngine js, double[] a) { dynamic r = js.Evaluate("[]"); foreach (var v in a) r.push(v); return r; }
    double stamp; Step at; bool overEmpty;

    /// What the JavaScript calls (`host`).
    public sealed class Host(GameThread g)
    {
        public string Seed => g.seed;
        public bool Direct => g.Direct; public bool ViewAsked => g.ViewAsked;   // no title: pictures, checks, drives; the view distance given on the command line
        // the sound (audio.js, Sound.cs)
        public bool HasSound => g.Heard != null; public double SoundTime() => g.Heard.Synth.Time; public void Sound(ITypedArray<double> a, int n) { var b = new double[n]; a.Read(0, (ulong)n, b, 0); a.Dispose(); g.Heard.Synth.Order(b, n); } public void SoundBuffer(int id, ITypedArray<float> d) => g.Heard.Synth.Buffer(id, d.ToArray());
        public void Deck(int i, int what, double v, string s) => g.Heard.Order(i, what, v, s); public double DeckAt(int i) => g.Heard.At(i); public double DeckLong(int i) => g.Heard.Long(i); public int DeckState(int i) => g.Heard.State(i); public void Muffle(int which, double v, double tau) => g.Heard.Muffle(which, v, tau);
        public string Kept() => g.Saves?.All() ?? "{}"; public bool Keep(string k, string v) => g.Saves?.Keep(k, v) ?? true; public void Aside() => g.Saves?.Aside();
        public string View => g.view;       // "far", "normal", or nothing: the game decides by the card's name
        public string Card => g.card;
        public int FarLights => g.lights;
        public void WorkerStart() => g.towns = new FarWorker(Path.Combine(g.data, "far-worker.js"));
        public void WorkerPost(string s) => g.towns.In.Add(s);
        public string WorkerTake() => g.towns.Out.TryDequeue(out var s) ? s : null;
        public void Log(string s) => GD.Print(s);
        // the HUD: what the page's code writes, and what it draws in two dimensions (Hud.cs, Canvas.cs)
        public void Write(string id, int how, string what) => g.Written.Enqueue((id, how, what));
        static Drawing Took(ITypedArray<float> a, int n, string words) { var d = new Drawing { A = new float[n], N = n, Words = words.Split('\n') }; if (n > 0) a.Read(0, (ulong)n, d.A, 0); a.Dispose(); return d; }
        public void Draw2D(int which, ITypedArray<float> a, int n, string words) { if (which == 0 && n == 0 && g.overEmpty) { a.Dispose(); return; } var d = Took(a, n, words); if (which == 0) { g.overEmpty = n == 0; Interlocked.Exchange(ref g.OverNew, d); } else if (which == 1) Interlocked.Exchange(ref g.RadarNew, d); else Interlocked.Exchange(ref g.MapNew, d); }
        public void Picture(int id, int w, int h, ITypedArray<float> a, int n, string words) { var d = Took(a, n, words); d.W = w; d.H = h; g.Pictures.Enqueue((id, d)); }
        public void PictureFree(int id) => g.Pictures.Enqueue((id, null));
        public void Marks(ITypedArray<double> a, string words) { var m = new Marks.List { A = a.ToArray(), Words = words.Length == 0 ? [] : words.Split('\n') }; a.Dispose(); Interlocked.Exchange(ref g.MarksNew, m); }
        public void Clear(double ms) => V8Tasks.Run(ms);
        string At(string p) => Path.Combine(g.data, p.Replace("..", ""));
        public int Size(string p) { var f = new FileInfo(At(p)); return f.Exists ? (int)f.Length : -1; }
        public void Read(string p, ITypedArray<byte> into) { var b = File.ReadAllBytes(At(p)); into.Write(b, 0, (ulong)b.Length, 0); }
        public void Reach(double view, double deep, double near) { g.View = (float)view; g.DeepR = (float)deep; g.NearR = (float)near; }
        public void Grass(int layer) => g.GrassLayer = layer;
        public void Facades(int brick, int tower, int shed, int house, int brickP, int shedP, int houseP, int newer) { g.FacadeL = new(brick, tower, shed, house); g.FacadeP = new(brickP, shedP, houseP, g.FacadeP.W); g.FacadeN = newer; }
        public void Ground(int i, int layer, int grain) { if (i < 7) { g.GroundL[i] = layer; g.GroundD[i] = grain; } }
        public void Shop(int layer) => g.FacadeP.W = layer;
        public void Grain(int stone, int wood, int metal) => g.GrainL = new(stone, wood, metal, 0);
        public void Textures(int size, int layers, ITypedArray<byte> color, ITypedArray<byte> mat) => g.Textures = (size, layers, color.ToArray(), mat.ToArray());
        void Add(Op o) { g.OpCount++; g.Ops.Enqueue(o); }
        static int[] Indices(ITypedArray<byte> idx, int ni, bool wide)
        {
            var b = idx.ToArray(); var r = new int[ni];
            if (wide) Buffer.BlockCopy(b, 0, r, 0, ni * 4); else { var s = MemoryMarshal.Cast<byte, ushort>(b); for (int i = 0; i < ni; i++) r[i] = s[i]; }
            return r;
        }
        public void Mesh(int id, int kind, int nv, int ni, int opaque, bool wide, double ox, double oy, ITypedArray<byte> verts, ITypedArray<byte> idx)
        {
            // lent buffers: new ones for each mesh had C# clear up its memory so often that frames waited for it
            var v = System.Buffers.ArrayPool<byte>.Shared.Rent((int)verts.Length); verts.Read(0, verts.Length, v, 0); var raw = System.Buffers.ArrayPool<byte>.Shared.Rent((int)idx.Length); idx.Read(0, idx.Length, raw, 0); verts.Dispose(); idx.Dispose();
            Add(new Op { Id = id, Kind = kind, Ox = ox, Oy = oy, Work = Builders.Run(() =>
            {
                var i = System.Buffers.ArrayPool<int>.Shared.Rent(ni); if (wide) Buffer.BlockCopy(raw, 0, i, 0, ni * 4); else { var s = MemoryMarshal.Cast<byte, ushort>(raw); for (int k = 0; k < ni; k++) i[k] = s[k]; }
                var b = MeshData.World(v, i, ni, nv, opaque, kind is 1 or 2); System.Buffers.ArrayPool<byte>.Shared.Return(v); System.Buffers.ArrayPool<byte>.Shared.Return(raw); System.Buffers.ArrayPool<int>.Shared.Return(i); return b;
            }) });
        }
        public void Trees(int id, double x, double y, int n, ITypedArray<byte> d) { var b = d.ToArray(); d.Dispose(); Add(new Op { Id = id, Kind = 9, Ox = x, Oy = y, Work = Builders.Run(() => MeshData.Trees(b, n)) }); }
        public void Statics(double x, double y, int n, ITypedArray<float> a, ITypedArray<byte> w) { g.Statics = (x, y, n, a.ToArray(), w.ToArray()); a.Dispose(); w.Dispose(); }
        public void Tones(ITypedArray<float> a, double mixed) { var b = a.ToArray(); g.Tones = new Godot.Vector3[b.Length / 3]; for (int i = 0; i < g.Tones.Length; i++) g.Tones[i] = new(b[i * 3], b[i * 3 + 1], b[i * 3 + 2]); g.Mixed = (float)mixed; }
        public bool Neon => g.Neon;
        public void Shape(int k, int nv, ITypedArray<byte> v, int ni, ITypedArray<byte> idx) => g.Shapes[k] = MeshData.Shape(v.ToArray(), nv, Indices(idx, ni, false));
        public void Far(int id, int shape, double x, double y, int n, ITypedArray<byte> d) { var b = d.ToArray(); d.Dispose(); Add(new Op { Id = id, Kind = shape == 4 ? 11 : 10, Shape = shape, Count = n, Ox = x, Oy = y, Work = Builders.Run(() => shape == 4 ? MeshData.FarLamps(b, n) : MeshData.FarBlocks(b, n)) }); }
        public void Free(int id) => Add(new Op { Id = id, Kind = -1 });
        public void Model(int id, int nv, int ni, bool wide, ITypedArray<byte> v, ITypedArray<byte> idx) => Add(new Op { Id = id, Kind = 100, Work = Task.FromResult(new Built { Model = new ModelData { V = v.ToArray(), I = Indices(idx, ni, wide) } }) });
        public void Prim(int id, int model, int first, int count) => Add(new Op { Id = id, Kind = 101, Model = model, First = first, Count = count });
        readonly System.Collections.Generic.Dictionary<int, ModelData> people = [];
        public void Person(int id, int nv, int ni, bool wide, ITypedArray<byte> v, ITypedArray<byte> idx) => people[id] = new ModelData { V = v.ToArray(), I = Indices(idx, ni, wide) };
        public void PersonPart(int id, int model, int first, int count) { var m = people[model]; Add(new Op { Id = id, Kind = 102, Work = Builders.Run(() => new Built { Opaque = MeshData.Person(m, first, count) }) }); }
        static T[] Fit<T>(T[] a, int n) => a.Length >= n ? a : new T[Math.Max(n, a.Length * 2)];
        public void Frame(ITypedArray<double> h, int nh, ITypedArray<float> m, int nm, ITypedArray<float> d, int nd, ITypedArray<int> gr, int ng, ITypedArray<float> l, int nl, ITypedArray<float> so, int ns, ITypedArray<float> cl, int nc, ITypedArray<float> pe, int np, ITypedArray<int> we, int nw)
        {
            if (!g.Spare.TryDequeue(out var s)) s = new Step();
            h.Read(0, (ulong)nh, s.H, 0);
            s.Meshes = Fit(s.Meshes, nm); if (nm > 0) m.Read(0, (ulong)nm, s.Meshes, 0); s.Nm = nm;
            s.Draws = Fit(s.Draws, nd); if (nd > 0) d.Read(0, (ulong)nd, s.Draws, 0); s.Nd = nd;
            s.Groups = Fit(s.Groups, ng); if (ng > 0) gr.Read(0, (ulong)ng, s.Groups, 0); s.Ng = ng;
            s.Lights = Fit(s.Lights, nl); if (nl > 0) l.Read(0, (ulong)nl, s.Lights, 0); s.Nl = nl;
            s.Solid = Fit(s.Solid, ns); if (ns > 0) so.Read(0, (ulong)ns, s.Solid, 0); s.Ns = ns; s.Clear = Fit(s.Clear, nc); if (nc > 0) cl.Read(0, (ulong)nc, s.Clear, 0); s.Nc = nc;
            s.People = Fit(s.People, np); if (np > 0) pe.Read(0, (ulong)np, s.People, 0); s.Np = np; s.Wear = Fit(s.Wear, nw); if (nw > 0) we.Read(0, (ulong)nw, s.Wear, 0); s.Nw = nw;
            h.Dispose(); m.Dispose(); d.Dispose(); gr.Dispose(); l.Dispose(); so.Dispose(); cl.Dispose(); pe.Dispose(); we.Dispose();   // the handles to the game's arrays: V8 keeps what they point to until they go
            s.Ops = g.OpCount; s.Time = g.stamp; g.at = s; g.Steps.Enqueue(s);
        }
    }
}
