using System;
using System.Collections.Generic;
using Godot;
using RS = Godot.RenderingServer;
namespace PortMeridian;

/// What the browser game drew with its 2D canvas (host/src/canvas.js writes it down): the radar, the map, lines over the picture. The numbers are played back
/// here into a canvas item of Godot's.
public sealed class Drawing { public float[] A = []; public int N; public string[] Words = []; public int W, H; }

public partial class Canvas : Control
{
    public Drawing What; public float Per = 1;   // Per: how many of its pixels make one here
    public Func<int, Texture2D> Picture = _ => null; public Vector2 From;
    public static double DrawMs; public override void _Draw() { double t0 = GameThread.Now; if (What != null) Play(GetCanvasItem(), What, new Transform2D(0, new Vector2(1 / Per, 1 / Per), 0, From), Picture); double ms = (GameThread.Now - t0) * 1000; DrawMs += (ms - DrawMs) * .1; Times.Add(ms); if (Times.Count > 2000) Times.RemoveRange(0, 1000); }
    public readonly List<double> Times = [];   // of each drawing, ms

    // ---- fonts: Inter at the weight that is asked for, with signs and little pictures from two others
    static FontFile inter; static readonly Dictionary<int, FontVariation> weights = [];
    public static Font Weight(int w)
    {
        if (weights.TryGetValue(w, out var f)) return f;
        if (inter == null) { FontFile Load(string n) => GD.Load<FontFile>("res://fonts/" + n + ".woff2"); inter = Load("inter"); inter.Fallbacks = [Load("inter-ext"), Load("symbols"), Load("emoji")]; }
        return weights[w] = new FontVariation { BaseFont = inter, VariationOpentype = new Godot.Collections.Dictionary { { TextServerManager.GetPrimaryInterface().NameToTag("wght"), Math.Clamp(w, 100, 900) } } };
    }

    struct State { public Transform2D M; public Color Fill, Stroke; public float[] Glow; public float W, Alpha, Size; public int Weight, Align, Base; public float[] Dash; public bool Round; public Vector3 Clip; }
    static Color C(float hi, float lo) { uint v = (uint)hi * 65536u + (uint)lo; return Color.Color8((byte)(v >> 16), (byte)(v >> 8), (byte)v, (byte)(v >> 24)); }

    public static void Play(Rid item, Drawing d, Transform2D basis, Func<int, Texture2D> picture)
    {
        var a = d.A; int n = d.N; var s = new State { M = basis, Fill = Colors.Black, Stroke = Colors.Black, W = 1, Alpha = 1, Size = 10, Weight = 400, Dash = [], Clip = new(0, 0, -1) }; var kept = new Stack<State>(); var path = new List<List<Vector2>>(); List<Vector2> run = null; Vector3 circle = new(0, 0, -1);
        void Move(Vector2 p) { run = [p]; path.Add(run); } void Line(Vector2 p) { if (run == null) Move(p); else run.Add(p); }
        void Fill(List<Vector2> p) { if (p.Count > 2) Poly(item, p, s); }
        for (int i = 0; i < n;)
        {
            int op = (int)a[i++];
            switch (op)
            {
                case 0: path.Clear(); run = null; circle.Z = -1; break;
                case 1: Move(s.M * new Vector2(a[i], a[i + 1])); i += 2; break;
                case 2: Line(s.M * new Vector2(a[i], a[i + 1])); i += 2; break;
                case 3: { float x = a[i], y = a[i + 1], r = a[i + 2]; Arc(x, y, r, r, 0, a[i + 3], a[i + 4], a[i + 5] > 0); circle = new(x, y, r); i += 6; break; }
                case 4: if (run is { Count: > 0 }) { run.Add(run[0]); } break;
                case 5: foreach (var p in path) Fill(p); break;
                case 6: foreach (var p in path) Stroke(item, p, s); break;
                case 7: { var r = new Rect2(a[i], a[i + 1], a[i + 2], a[i + 3]); i += 4; if (s.Glow == null && Math.Abs(s.M.X.Y) < 1e-6 && Math.Abs(s.M.Y.X) < 1e-6) RS.CanvasItemAddRect(item, (s.M * r).Abs(), Of(s.Fill, s.Alpha)); else Poly(item, Corners(s.M, r), s); break; }
                case 8: { var p = Corners(s.M, new Rect2(a[i], a[i + 1], a[i + 2], a[i + 3])); p.Add(p[0]); i += 4; Stroke(item, p, s); break; }
                case 9: kept.Push(s); break;
                case 10: if (kept.Count > 0) s = kept.Pop(); break;
                case 11: s.M = s.M.TranslatedLocal(new Vector2(a[i], a[i + 1])); i += 2; break;
                case 12: s.M = s.M.RotatedLocal(a[i++]); break;
                case 13: s.M = s.M.ScaledLocal(new Vector2(a[i], a[i + 1])); i += 2; break;
                case 14: s.M = basis * new Transform2D(new Vector2(a[i], a[i + 1]), new Vector2(a[i + 2], a[i + 3]), new Vector2(a[i + 4], a[i + 5])); i += 6; break;
                case 15: s.Fill = C(a[i], a[i + 1]); s.Glow = null; i += 2; break;
                case 16: s.Stroke = C(a[i], a[i + 1]); i += 2; break;
                case 17: s.W = a[i++]; break;
                case 18: s.Alpha = a[i++]; break;
                case 19: { int k = (int)a[i++]; s.Dash = a.AsSpan(i, k).ToArray(); i += k; break; }
                case 20: s.Size = a[i]; s.Weight = (int)a[i + 1]; i += 2; break;
                case 21: s.Align = (int)a[i++]; break;
                case 22: s.Base = (int)a[i++]; break;
                case 23: case 24: { string w = (int)a[i] < d.Words.Length ? d.Words[(int)a[i]] : ""; Words(item, w, new Vector2(a[i + 1], a[i + 2]), s, op == 24); i += 3; break; }
                case 25: { var t = picture((int)a[i]); if (t != null) { RS.CanvasItemAddSetTransform(item, s.M); RS.CanvasItemAddTextureRect(item, new Rect2(a[i + 1], a[i + 2], a[i + 3], a[i + 4]), t.GetRid(), false, new Color(1, 1, 1, s.Alpha)); RS.CanvasItemAddSetTransform(item, Transform2D.Identity); } i += 5; break; }
                case 26: { var c = s.M * new Vector2(a[i], a[i + 1]); var e = s.M * new Vector2(a[i + 2], a[i + 3]); i += 4; if (run == null) Move(c); var o = run[^1]; for (int k = 1; k <= 12; k++) { float t = k / 12f; run.Add(o.Lerp(c, t).Lerp(c.Lerp(e, t), t)); } break; }
                case 27: if (circle.Z > 0) { var m = s.M * new Vector2(circle.X, circle.Y); s.Clip = new(m.X, m.Y, circle.Z * Much(s.M)); } break;   // (only ever a circle)
                case 28: Arc(a[i], a[i + 1], a[i + 2], a[i + 3], a[i + 4], a[i + 5], a[i + 6], false); i += 7; break;
                case 29: s.Round = a[i++] > 0; break;
                case 30: i += 4; break;
                case 31: case 32: { int of = (int)a[i], k = (int)a[i + 5]; var g = a.AsSpan(i, 6 + k * 3).ToArray(); if (of == 15) s.Glow = [op, .. g]; else s.Stroke = C(g[7], g[8]); i += 6 + k * 3; break; }
                case 33: foreach (var p in Corners(s.M, new Rect2(a[i], a[i + 1], a[i + 2], a[i + 3]))) Line(p); if (run != null) run.Add(run[0]); i += 5; break;
                default: GD.PushWarning($"canvas: no call {op}"); return;
            }
        }
        void Arc(float x, float y, float rx, float ry, float turn, float from, float to, bool back)
        {
            float all = to - from; if (!back && all < 0) all = Mathf.PosMod(all, Mathf.Tau); else if (back && all > 0) all = -Mathf.PosMod(-all, Mathf.Tau); all = Math.Clamp(all, -Mathf.Tau, Mathf.Tau); int m = Math.Clamp((int)(Math.Abs(all) * Math.Sqrt(Math.Max(rx, ry) * Much(s.M)) * 1.3f) + 4, 5, 64);
            for (int k = 0; k <= m; k++) { float q = from + all * k / m; var p = new Vector2(Mathf.Cos(q) * rx, Mathf.Sin(q) * ry); if (turn != 0) p = p.Rotated(turn); Line(s.M * (p + new Vector2(x, y))); }
        }
    }
    static float Much(Transform2D m) => MathF.Sqrt(Math.Abs(m.Determinant()));
    static Color Of(Color c, float alpha) => new(c.R, c.G, c.B, c.A * alpha);
    static List<Vector2> Corners(Transform2D m, Rect2 r) => [m * r.Position, m * new Vector2(r.End.X, r.Position.Y), m * r.End, m * new Vector2(r.Position.X, r.End.Y)];
    static void Poly(Rid item, List<Vector2> p, in State s)
    {
        if (p.Count > 3 && p[0].DistanceSquaredTo(p[^1]) < 1e-6f) p = p.GetRange(0, p.Count - 1); if (p.Count < 3) return; var v = p.ToArray(); float turn = 0; bool convex = true;
        for (int i = 0; i < v.Length && convex; i++) { float c = (v[(i + 1) % v.Length] - v[i]).Cross(v[(i + 2) % v.Length] - v[(i + 1) % v.Length]); if (Math.Abs(c) < 1e-5f) continue; if (turn == 0) turn = c; else if (turn * c < 0) convex = false; }
        int[] ix; if (convex) { ix = new int[(v.Length - 2) * 3]; for (int i = 0; i < v.Length - 2; i++) { ix[i * 3] = 0; ix[i * 3 + 1] = i + 1; ix[i * 3 + 2] = i + 2; } } else { ix = Geometry2D.TriangulatePolygon(v); if (ix.Length == 0) return; }
        var col = new Color[v.Length]; for (int i = 0; i < v.Length; i++) col[i] = Of(s.Glow == null ? s.Fill : Glow(s, v[i]), s.Alpha); RS.CanvasItemAddTriangleArray(item, ix, v, col);
    }
    static Color Glow(in State s, Vector2 at)
    {   // [kind, which style, x0, y0, x1, y1 or x, y, r0, r1, how many, then each: where, its colour]
        var g = s.Glow; var p = s.M.AffineInverse() * at; float t; if (g[0] == 31) { var o = new Vector2(g[2], g[3]); var u = new Vector2(g[4], g[5]) - o; t = (p - o).Dot(u) / Math.Max(1e-6f, u.LengthSquared()); } else t = (p.DistanceTo(new Vector2(g[2], g[3])) - g[4]) / Math.Max(1e-6f, g[5] - g[4]);
        int n = (int)g[6]; var last = C(g[8], g[9]); float was = g[7]; if (t <= was) return last; for (int i = 1; i < n; i++) { float k = g[7 + i * 3]; var c = C(g[8 + i * 3], g[9 + i * 3]); if (t <= k) return last.Lerp(c, (t - was) / Math.Max(1e-6f, k - was)); last = c; was = k; } return last;
    }
    static void Stroke(Rid item, List<Vector2> p, in State s)
    {
        if (p.Count < 2) return; float w = s.W * Much(s.M); var c = Of(s.Stroke, s.Alpha * Math.Min(1, w)); w = Math.Max(w, 1); if (c.A <= 0) return;
        if (s.Clip.Z > 0) { var o = new Vector2(s.Clip.X, s.Clip.Y); var part = new List<Vector2>(); for (int i = 0; i + 1 < p.Count; i++) { int m = Math.Clamp((int)(p[i].DistanceTo(p[i + 1]) / 3), 1, 40); for (int k = 0; k <= m; k++) { var q = p[i].Lerp(p[i + 1], (float)k / m); if (q.DistanceTo(o) <= s.Clip.Z) part.Add(q); else if (part.Count > 0) { Put(part, false); part = []; } } } Put(part, false); return; }
        if (s.Dash.Length < 2) { Put(p, s.Round); return; }
        float unit = Much(s.M); int at = 0; float left = Math.Max(.5f, s.Dash[0] * unit); bool on = true; var dash = new List<Vector2> { p[0] };
        for (int i = 0; i + 1 < p.Count; i++) { var q = p[i]; float l = q.DistanceTo(p[i + 1]); var u = l > 0 ? (p[i + 1] - q) / l : default; while (l > left) { q += u * left; l -= left; if (on) { dash.Add(q); Put(dash, s.Round); } dash = [q]; on = !on; at = (at + 1) % s.Dash.Length; left = Math.Max(.5f, s.Dash[at] * unit); } left -= l; if (on) dash.Add(p[i + 1]); else dash = [p[i + 1]]; }
        if (on) Put(dash, s.Round);
        void Put(List<Vector2> l, bool round)
        {
            var v = new List<Vector2>(l.Count); foreach (var q in l) if (v.Count == 0 || v[^1].DistanceSquaredTo(q) > .04f) v.Add(q); if (v.Count < 2) return;
            if (v.Count == 2) RS.CanvasItemAddLine(item, v[0], v[1], c, w, w < 24); else RS.CanvasItemAddPolyline(item, v.ToArray(), new Color[] { c }, w, w < 24); if (round && w > 3 && c.A > .9f) { RS.CanvasItemAddCircle(item, v[0], w / 2, c); RS.CanvasItemAddCircle(item, v[^1], w / 2, c); }
        }
    }
    static void Words(Rid item, string t, Vector2 at, in State s, bool outline)
    {
        var f = Weight(s.Weight); float k = Much(s.M); int size = Math.Max(1, (int)MathF.Round(s.Size * k)); var p = s.M * at; float w = f.GetStringSize(t, HorizontalAlignment.Left, -1, size).X; if (s.Align == 1) p.X -= w / 2; else if (s.Align == 2) p.X -= w;
        if (s.Base == 1) p.Y += (f.GetAscent(size) - f.GetDescent(size)) * .38f; else if (s.Base == 2) p.Y += f.GetAscent(size) * .8f; if (outline) f.DrawStringOutline(item, p, t, HorizontalAlignment.Left, -1, size, Math.Max(1, (int)(s.W * k)), Of(s.Stroke, s.Alpha)); else f.DrawString(item, p, t, HorizontalAlignment.Left, -1, size, Of(s.Fill, s.Alpha));
    }
}
