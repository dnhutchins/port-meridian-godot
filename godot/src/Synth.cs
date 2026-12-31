using System;
using System.Collections.Generic;
namespace PortMeridian;

/// The browser's sound machine, as far as the game uses it: tones, noise, filters, loudness, left and right, delay, each after the Web Audio standard and compared with a
/// browser sample by sample (host/check-sound.mjs). It gets orders with a time (host/src/audio.js) and gives stereo, 128 samples at a time. Nothing of Godot in it.
public sealed class Synth
{
    public const int Rate = 48000, Block = 128; long at; public double Time => (double)System.Threading.Volatile.Read(ref at) / Rate;
    readonly Dictionary<int, Node> nodes = []; readonly Dictionary<int, float[]> buffers = []; readonly Node dest = new() { Kind = 0, Kept = true }; readonly List<Node> sources = [], delays = [], ended = []; public int Nodes => nodes.Count;
    public Synth() { dest.P = [new Param { V = 1 }]; nodes[0] = dest; }

    struct Event { public int Kind; public double V, T, Tau; }
    /// A value that changes in time: 0 set, 1 straight to, 2 by a factor to, 3 towards. And what is connected to it is added.
    sealed class Param
    {
        public double V; readonly List<Event> ev = []; int cur = -1; double from; public readonly List<Node> In = []; public readonly float[] Buf = new float[Block]; public bool Flat;
        public void Add(int kind, double v, double t, double tau, double now)
        {
            if (kind is 1 or 2 && ev.Count == 0) ev.Add(new() { Kind = 0, V = V, T = now }); int i = ev.Count; while (i > 0 && ev[i - 1].T > t) i--; ev.Insert(i, new() { Kind = kind, V = v, T = t, Tau = tau }); if (i <= cur) cur++;
        }
        public void Fill(Synth s, long at)
        {
            Flat = In.Count == 0; if (ev.Count == 0 || cur == ev.Count - 1 && (cur < 0 || ev[cur].Kind != 3 || Math.Abs(V - ev[cur].V) < 1e-7 * (1 + Math.Abs(V)))) { if (cur >= 0 && ev[cur].Kind == 3) V = ev[cur].V; Array.Fill(Buf, (float)V); }
            else
            {
                Flat = false; double k = 0; int kFor = -2;
                for (int i = 0; i < Block; i++)
                {
                    double t = (double)(at + i) / Rate; while (cur + 1 < ev.Count && ev[cur + 1].T <= t + 1e-9) { cur++; var c = ev[cur]; if (c.Kind != 3) V = c.V; from = V; kFor = -2; }
                    if (cur + 1 < ev.Count && ev[cur + 1].Kind is 1 or 2 && cur + 1 < ev.Count) { var n = ev[cur + 1]; double t0 = cur >= 0 ? ev[cur].T : t, q = (t - t0) / Math.Max(1e-9, n.T - t0); V = n.Kind == 1 ? from + (n.V - from) * q : from * n.V > 0 ? from * Math.Pow(n.V / from, q) : from; }
                    else if (cur >= 0 && ev[cur].Kind == 3) { if (kFor != cur) { kFor = cur; k = ev[cur].Tau > 0 ? 1 - Math.Exp(-1 / (Rate * ev[cur].Tau)) : 1; if (i == 0 && ev[cur].T < t - 1.0 / Rate) { } } Buf[i] = (float)V; V += (ev[cur].V - V) * k; continue; }
                    Buf[i] = (float)V;
                }
                if (cur > 0) { ev.RemoveRange(0, cur); cur = 0; }
            }
            foreach (var n in In) { s.Run(n); for (int i = 0; i < Block; i++) Buf[i] += n.Stereo ? (n.L[i] + n.R[i]) * .5f : n.L[i]; }
        }
    }
    sealed class Node
    {
        public int Id, Kind, Type; public Param[] P = []; public readonly List<Node> In = []; public readonly List<(Node n, int p)> Out = []; public float[] L = new float[Block], R = new float[Block]; public bool Stereo, Kept, Fed, Gone; public long Done = -1;
        public double Start = double.PositiveInfinity, Stop = double.PositiveInfinity, Offset, Phase = -1; public float[] Data; public bool Loop; public double A1, A2, X1, X2, Y1, Y2, B0, B1, B2, FreqWas = -1, QWas; public double Rx1, Rx2, Ry1, Ry2; public float[] Ring, Late; public int Head; public Dictionary<Node, bool> Round; public bool Quiet;
    }

    public void Buffer(int id, float[] d) { lock (nodes) buffers[id] = d; }
    public void Order(double[] a, int n)
    {
        lock (nodes) for (int i = 0; i < n;)
            {
                int op = (int)a[i++]; Node N(double id) => nodes.GetValueOrDefault((int)id); double now = Time;
                switch (op)
                {
                    case 1: { var q = new Node { Id = (int)a[i], Kind = (int)a[i + 1] }; i += 2; q.P = q.Kind switch { 0 => [new Param { V = 1 }], 1 => [new Param { V = 440 }], 2 => [new Param { V = 350 }, new Param { V = 1 }], 3 or 4 => [new Param()], _ => [] }; if (q.Kind == 4) { q.Ring = new float[Rate / 2 + Block * 2]; q.Late = new float[Block]; q.Round = []; delays.Add(q); } nodes[q.Id] = q; break; }
                    case 2: { if (N(a[i]) is { } x && N(a[i + 1]) is { } y) { y.In.Add(x); y.Fed = true; x.Out.Add((y, -1)); } i += 2; break; }
                    case 3: { if (N(a[i]) is { } x && N(a[i + 1]) is { } y) { y.P[(int)a[i + 2]].In.Add(x); x.Out.Add((y, (int)a[i + 2])); } i += 3; break; }
                    case 4: N(a[i])?.P[(int)a[i + 1]].Add((int)a[i + 2], a[i + 3], Math.Max(a[i + 4], now), a[i + 5], now); i += 6; break;
                    case 5: { if (N(a[i]) is { } x) { x.Type = (int)a[i + 1]; x.FreqWas = -1; } i += 2; break; }
                    case 7: { if (N(a[i]) is { } x) { x.Start = Math.Max(a[i + 1], now); x.Offset = a[i + 2]; sources.Add(x); } i += 3; break; }
                    case 8: { if (N(a[i]) is { } x) x.Stop = a[i + 1]; i += 2; break; }
                    case 9: { if (N(a[i]) is { } x) x.Data = buffers.GetValueOrDefault((int)a[i + 1]); i += 2; break; }
                    case 10: { if (N(a[i]) is { } x) x.Loop = a[i + 1] > 0; i += 2; break; }
                    default: throw new InvalidOperationException("sound: no order " + op);
                }
            }
    }

    // ---- tones without the overtones the samples can't hold: a table for each third of an octave, as Chromium makes them, two of them mixed
    const int Size = 4096, Ranges = 36; static readonly float[][][] tables = [null, Tables(1), Tables(2), Tables(3)];
    static float[][] Tables(int wave)
    {
        var all = new float[Ranges][]; double scale = 0; for (int r = 0; r < Ranges; r++)
        {
            int most = Math.Max(1, (int)(Size / 2 * Math.Pow(2, -r / 3.0))); var d = new double[Size]; most = Math.Min(most, Size / 2 - 1);
            for (int n = 1; n <= most; n++) { double b = wave switch { 1 => (n & 1) == 1 ? 4 / (n * Math.PI) : 0, 2 => (n & 1) == 1 ? 2 / (n * Math.PI) : -2 / (n * Math.PI), _ => (n & 1) == 0 ? 0 : 8 / (n * Math.PI * n * Math.PI) * ((n & 3) == 1 ? 1 : -1) }; if (b == 0) continue; double c = Math.Cos(2 * Math.PI * n / Size) * 2, s0 = 0, s1 = Math.Sin(2 * Math.PI * n / Size); d[1] += b * s1; for (int i = 2; i < Size; i++) { double s = c * s1 - s0; s0 = s1; s1 = s; d[i] += b * s; } }
            if (r == 0) foreach (var v in d) scale = Math.Max(scale, Math.Abs(v)); all[r] = Array.ConvertAll(d, v => (float)(v / scale));
        }
        return all;
    }
    /// The tables take a quarter of a second to make: before the first sound, not in it.
    public static int Ready() => tables.Length;
    static float Look(float[] t, double p) { p *= Size; int i = (int)p; float f = (float)(p - i); return t[i & Size - 1] * (1 - f) + t[i + 1 & Size - 1] * f; }

    void Run(Node n)
    {
        if (n.Done == at) return; n.Done = at; foreach (var p in n.P) p.Fill(this, at); var L = n.L; var R = n.R;
        if (n.Kind is 1 or 5) { Source(n); return; }
        if (n.Kind == 4) { int back = (int)Math.Round(n.P[0].Buf[0] * Rate); for (int i = 0; i < Block; i++) L[i] = n.Ring[(n.Head + i - back + n.Ring.Length) % n.Ring.Length]; n.Stereo = false; return; }   // (what goes in is taken at the end: that is how a ring of nodes is cut)
        n.Stereo = false; foreach (var q in n.In) { Run(q); n.Stereo |= q.Stereo; } Array.Clear(L); if (n.Stereo) Array.Clear(R); foreach (var q in n.In) for (int i = 0; i < Block; i++) { L[i] += q.L[i]; if (n.Stereo) R[i] += q.Stereo ? q.R[i] : q.L[i]; }
        switch (n.Kind)
        {
            case 0: { var g = n.P[0].Buf; for (int i = 0; i < Block; i++) { L[i] *= g[i]; if (n.Stereo) R[i] *= g[i]; } break; }
            case 2: Filter(n, L, ref n.X1, ref n.X2, ref n.Y1, ref n.Y2); if (n.Stereo) Filter(n, R, ref n.Rx1, ref n.Rx2, ref n.Ry1, ref n.Ry2); break;
            case 3:
                {
                    var p = n.P[0].Buf; float l = 0, r = 0, was = float.NaN; for (int i = 0; i < Block; i++)
                    {
                        float v = Math.Clamp(p[i], -1, 1); if (v != was) { was = v; double x = n.Stereo ? (v <= 0 ? v + 1 : v) : (v + 1) / 2; l = (float)Math.Cos(x * Math.PI / 2); r = (float)Math.Sin(x * Math.PI / 2); }
                        if (!n.Stereo) { float m = L[i]; L[i] = m * l; R[i] = m * r; } else if (v <= 0) { L[i] += R[i] * l; R[i] *= r; } else { R[i] += L[i] * r; L[i] *= l; }
                    }
                    n.Stereo = true; break;
                }
        }
    }
    static void Shape(Node n, double f, double q)
    {
        n.FreqWas = f; n.QWas = q; double w = Math.PI * 2 * Math.Clamp(f / Rate, 0, .5), c = Math.Cos(w), s = Math.Sin(w), al = n.Type == 2 ? s / (2 * Math.Max(1e-6, q)) : s / (2 * Math.Pow(10, q / 20)), a0 = 1 + al; if (n.Type == 2) { n.B0 = al / a0; n.B1 = 0; n.B2 = -al / a0; } else if (n.Type == 1) { n.B0 = (1 + c) / 2 / a0; n.B1 = -(1 + c) / a0; n.B2 = n.B0; } else { n.B0 = (1 - c) / 2 / a0; n.B1 = (1 - c) / a0; n.B2 = n.B0; }
        n.A1 = -2 * c / a0; n.A2 = (1 - al) / a0;
    }
    static void Filter(Node n, float[] d, ref double x1, ref double x2, ref double y1, ref double y2)
    {
        var f = n.P[0].Buf; var q = n.P[1].Buf; for (int i = 0; i < Block; i++) { if ((i & 3) == 0 && (f[i] != n.FreqWas || q[i] != n.QWas)) Shape(n, f[i], q[i]); double x = d[i], y = n.B0 * x + n.B1 * x1 + n.B2 * x2 - n.A1 * y1 - n.A2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; d[i] = (float)y; }
        if (Math.Abs(y1) < 1e-15 && Math.Abs(y2) < 1e-15) y1 = y2 = 0;
    }
    void Source(Node n)
    {
        var L = n.L; n.Stereo = false; double t0 = (double)at / Rate; if (n.Start >= t0 + (double)Block / Rate || n.Stop <= t0 || n.Kind == 5 && n.Data == null) { Array.Clear(L); return; }
        var f = n.Kind == 1 ? n.P[0].Buf : null; var tab = n.Kind == 1 ? tables[n.Type] : null; float[] hi = null, lo = null; float mix = 0, was = float.NaN; int skip = n.Phase < 0 ? Math.Clamp((int)Math.Ceiling(n.Start * Rate - at), 0, Block - 1) : 0;   // (Chromium: the pitch is counted from the block's start, also when the tone begins in the middle of it)
        for (int i = 0; i < Block; i++)
        {
            if (at + i < Math.Ceiling(n.Start * Rate) || at + i >= Math.Ceiling(n.Stop * Rate)) { L[i] = 0; continue; }
            if (n.Kind == 5) { if (n.Phase < 0) n.Phase = Math.Round(n.Offset * Rate); int len = n.Data.Length; if (n.Phase >= len) { if (n.Loop) n.Phase %= len; else { L[i] = 0; continue; } } int k = (int)n.Phase; float g = (float)(n.Phase - k); L[i] = n.Data[k] * (1 - g) + n.Data[k + 1 < len ? k + 1 : n.Loop ? 0 : k] * g; n.Phase++; continue; }
            float hz = f[Math.Max(0, i - skip)]; if (n.Phase < 0) n.Phase = 0; if (tab == null) L[i] = (float)Math.Sin(n.Phase * 2 * Math.PI);
            else { if (hz != was) { was = hz; double pr = Math.Clamp(1 + Math.Log2(Math.Max(1e-3, Math.Abs(was)) / (Rate / 2.0 / (Size / 2))) * 3, 0, Ranges - 1); int r = (int)pr; hi = tab[r]; lo = tab[Math.Min(r + 1, Ranges - 1)]; mix = (float)(pr - r); } L[i] = Look(hi, n.Phase) * (1 - mix) + Look(lo, n.Phase) * mix; }
            n.Phase += hz / Rate; n.Phase -= Math.Floor(n.Phase);
        }
    }
    void Gone(Node n)
    {   // a tone that has ended, and what only it went through
        if (n.Gone || n.Kept) return; n.Gone = true; nodes.Remove(n.Id); foreach (var (to, p) in n.Out) { if (p >= 0) to.P[p].In.Remove(n); else { to.In.Remove(n); if (to.Fed && to.In.Count == 0 && to.Kind != 4) Gone(to); } }
    }
    static bool Comes(Node d, Node q) { if (d.Round.TryGetValue(q, out var c)) return c; var seen = new HashSet<Node>(); var go = new Stack<Node>([d]); while (go.TryPop(out var n)) if (seen.Add(n)) foreach (var (to, _) in n.Out) go.Push(to); return d.Round[q] = seen.Contains(q); }
    public void Render(float[] l, float[] r, int from)
    {
        lock (nodes)
        {
            // a ring of nodes (the tunnel's echo): what comes round is a block late, as in Chromium
            foreach (var d in delays) { Array.Clear(d.Late); foreach (var q in d.In) if (Comes(d, q)) for (int i = 0; i < Block; i++) d.Late[i] += q.Stereo ? (q.L[i] + q.R[i]) * .5f : q.L[i]; }
            Run(dest); Array.Copy(dest.L, 0, l, from, Block); Array.Copy(dest.Stereo ? dest.R : dest.L, 0, r, from, Block);
            foreach (var d in delays) { foreach (var q in d.In) Run(q); for (int i = 0; i < Block; i++) { float v = d.Late[i]; foreach (var q in d.In) if (!d.Round[q]) v += q.Stereo ? (q.L[i] + q.R[i]) * .5f : q.L[i]; d.Ring[(d.Head + i) % d.Ring.Length] = v; } d.Head = (d.Head + Block) % d.Ring.Length; }
            double end = (double)(at + Block) / Rate; foreach (var s in sources) { if (s.Done != at) { s.Done = at; } if (s.Stop <= end || !s.Loop && s.Kind == 5 && s.Data != null && s.Phase >= s.Data.Length) ended.Add(s); }
            foreach (var s in ended) { sources.Remove(s); Gone(s); } ended.Clear(); System.Threading.Volatile.Write(ref at, at + Block);
        }
    }
    /// `--sound-test=folder`: orders from a file (check-sound.mjs), samples into another. A row of [time, how many, orders...], the buffers beside it.
    public static void Test(string dir)
    {
        foreach (var f in System.IO.Directory.GetFiles(dir, "*.orders"))
        {
            static double[] D(string p) { var b = System.IO.File.ReadAllBytes(p); var d = new double[b.Length / 8]; System.Buffer.BlockCopy(b, 0, d, 0, d.Length * 8); return d; } var a = D(f); var s = new Synth(); var nb = System.IO.File.ReadAllBytes(System.IO.Path.Combine(dir, "noise.f32")); var noise = new float[nb.Length / 4]; System.Buffer.BlockCopy(nb, 0, noise, 0, nb.Length); s.Buffer(1, noise); int total = (int)a[0], i = 1; var l = new float[total]; var r = new float[total]; int blocks = total / Block; var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int b = 0; b < blocks; b++) { while (i < a.Length && a[i] <= (double)(b * Block) / Rate + 1e-9) { int n = (int)a[i + 1]; s.Order(a[(i + 2)..(i + 2 + n)], n); i += 2 + n; } s.Render(l, r, b * Block); }
            var o = new byte[total * 8]; System.Buffer.BlockCopy(l, 0, o, 0, total * 4); System.Buffer.BlockCopy(r, 0, o, total * 4, total * 4); System.IO.File.WriteAllBytes(System.IO.Path.ChangeExtension(f, ".f32"), o); Console.WriteLine($"{System.IO.Path.GetFileNameWithoutExtension(f)}: {sw.Elapsed.TotalMilliseconds / (total / (double)Rate):F1} ms for a second of it, {s.Nodes} nodes left");
        }
    }
}
