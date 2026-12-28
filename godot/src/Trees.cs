using System;
using System.Collections.Generic;
using Godot;

namespace PortMeridian;

/// The trees: five that are grown here, broadleaf and conifer, each at two levels of detail with sprays of leaves on real branches,
/// and two simple solid ones for far off. Measures as the game has them: a broadleaf is scaled by its radius, a conifer's height is metres.
public sealed class Trees
{
    public const int Broad = 3, Pines = 2, Kinds = Broad + Pines; public readonly ArrayMesh[] Near = new ArrayMesh[Kinds], Mid = new ArrayMesh[Kinds], Far = new ArrayMesh[Kinds];
    public readonly ImageTexture Sprays;   // (bushes and hedges have them too: frame.js, __spray)
    public float NearTo, MidTo; public readonly float FarTo = 680; readonly float near1, mid1; readonly List<(ShaderMaterial m, int level)> mats = [];
    static readonly string[] Leaf = ["3c6843", "4b7b50", "5d8a4e", "477838", "5a8b42", "6c9a4b", "33603f", "40714b", "528159", "76782f", "8e8738", "a8933d"], Pine = ["22503a", "2b5a40", "386a4a"];

    public Trees(float view)
    {
        near1 = view > 1 ? 75 : 45; mid1 = view > 1 ? 280 : 160; var spray = Sprays = Spray(); var needles = Needles();
        ShaderMaterial Mat(string def, Texture2D t, int level)
        {
            var m = World.Made($"shader_type spatial;\nrender_mode cull_disabled, skip_vertex_transform{(def == "LEAF" ? ", alpha_to_coverage" : "")};\n{(def != "" ? $"#define {def}\n" : "")}#include \"res://shaders/tree.gdshaderinc\"\n"); if (t != null) m.SetShaderParameter("leaf_tex", t); mats.Add((m, level)); return m;
        }
        ShaderMaterial w0 = Mat("", null, 0), w1 = Mat("", null, 1), solid = Mat("SOLID", null, 2), b0 = Mat("LEAF", spray, 0), b1 = Mat("LEAF", spray, 1), p0 = Mat("LEAF", needles, 0), p1 = Mat("LEAF", needles, 1); Reach(1);
        for (int k = 0; k < Kinds; k++)
        {
            bool pine = k >= Broad; Near[k] = pine ? Conifer(k, true) : Broadleaf(k, true); Mid[k] = pine ? Conifer(k, false) : Broadleaf(k, false); Far[k] = Solid(pine);
            Near[k].SurfaceSetMaterial(0, w0); Mid[k].SurfaceSetMaterial(0, w1); Near[k].SurfaceSetMaterial(1, pine ? p0 : b0); Mid[k].SurfaceSetMaterial(1, pine ? p1 : b1); Far[k].SurfaceSetMaterial(0, solid);
        }
    }
    public void Reach(float k) { NearTo = near1 * k; MidTo = mid1 * k; foreach (var (m, l) in mats) m.SetShaderParameter("lod", l == 0 ? new Vector2(0, NearTo) : l == 1 ? new Vector2(NearTo, MidTo) : new Vector2(MidTo, FarTo)); }
    public void Look(Vector3 cam) { foreach (var (m, _) in mats) m.SetShaderParameter("cam", cam); }
    /// Which of the five a tree is, and its leaves' colour, from its place: the same tree every time.
    public static int Kind(float h, bool pine) => pine ? Broad + (int)(h * 97) % Pines : (int)(h * 97) % Broad;
    public static Color Tint(float a, float b, bool pine) { var c = new Color(pine ? Pine[(int)(a * 2.999f)] : Leaf[(b < .07f ? 9 : (int)(b * 40) % 3 * 3) + (int)(a * 2.999f)]); float k = .92f + .2f * b; return new Color(c.R * k, c.G * k, c.B * k); }

    // ---- growing
    sealed class Build
    {
        public readonly SurfaceTool Wood = new(), Leaves = new(); readonly RandomNumberGenerator r = new(); public Build(int seed) { r.Seed = (ulong)seed * 7919 + 11; Wood.Begin(Mesh.PrimitiveType.Triangles); Leaves.Begin(Mesh.PrimitiveType.Triangles); }
        public float R(float a, float b) => r.RandfRange(a, b);
        public void Limb(Vector3 a, Vector3 b, float ra, float rb, int n)
        {
            var d = (b - a).Normalized(); var s = d.Cross(Math.Abs(d.Y) < .9f ? Vector3.Up : Vector3.Right).Normalized(); var t = d.Cross(s); float len = a.DistanceTo(b);
            void V(int i, bool top) { float w = i * Mathf.Tau / n; var o = s * Mathf.Cos(w) + t * Mathf.Sin(w); Wood.SetNormal(o); Wood.SetUV(new Vector2((float)i / n, top ? len : 0)); Wood.SetUV2(new Vector2(1, 0)); Wood.SetColor(Colors.White); Wood.AddVertex(top ? b + o * rb : a + o * ra); }
            for (int i = 0; i < n; i++) { V(i, false); V(i, true); V(i + 1, true); V(i, false); V(i + 1, true); V(i + 1, false); }
        }
        /// A spray: a card at p, facing n, `up` its stem's way; the light sees it as part of the crown (out).
        public void Card(Vector3 p, Vector3 n, Vector3 up, Vector2 size, Vector3 o, float loose)
        {
            n = n.Normalized(); var x = up.Cross(n).Normalized(); var y = n.Cross(x); float ph = r.Randf(); bool flip = r.Randf() < .5f; float k = r.RandfRange(.82f, 1.12f); var c = new Color(k, k, k); o = o.Normalized();
            void V(float a, float b) { Leaves.SetNormal(o); Leaves.SetUV(new Vector2(flip ? 1 - a : a, 1 - b)); Leaves.SetUV2(new Vector2(ph, loose)); Leaves.SetColor(c); Leaves.AddVertex(p + x * (a - .5f) * size.X + y * b * size.Y); }
            V(0, 0); V(0, 1); V(1, 1); V(0, 0); V(1, 1); V(1, 0);
        }
        public ArrayMesh Done() { var m = Wood.Commit(); return Leaves.Commit(m); }
    }
    static ArrayMesh Broadleaf(int kind, bool near)
    {   // a trunk, four or five limbs, and a clump of leaves round the end of each and of its branches
        var g = new Build(kind + 1); int limbs = kind == 2 ? 4 : 5; float tall = kind == 1 ? 1.15f : 1, wide = kind == 1 ? 1.05f : kind == 2 ? 1.34f : 1.2f; var fork = new Vector3(g.R(-.05f, .05f), 1.45f * tall, g.R(-.05f, .05f)); int sides = near ? 10 : 5; g.Limb(new(0, .34f, 0), fork, .165f, .105f, sides); g.Limb(new(0, .10f, 0), new(0, .34f, 0), .195f, .165f, sides); g.Limb(new(0, -.3f, 0), new(0, .10f, 0), .29f, .195f, sides);   // it spreads at the foot
        var heart = new Vector3(0, 2.85f * tall, 0); var clumps = new List<(Vector3 c, float r)> { (new(g.R(-.15f, .15f), 3.55f * tall, g.R(-.15f, .15f)), .78f * wide), (heart, .8f * wide) };
        for (int i = 0; i < limbs; i++)
        {
            float a = i * Mathf.Tau / limbs + g.R(-.3f, .3f), lean = g.R(.55f, .85f) * wide, up = g.R(.75f, 1.25f) * tall; var e = fork + new Vector3(Mathf.Cos(a) * lean, up, Mathf.Sin(a) * lean); g.Limb(fork, e, .085f, .05f, near ? 6 : 4); clumps.Add((e + new Vector3(0, .18f, 0), g.R(.60f, .76f) * wide));
            if (near) for (int k = 0; k < 3; k++) { float b = a + (k - 1) * .8f + g.R(-.2f, .2f); g.Limb(e, e + new Vector3(Mathf.Cos(b) * .5f * wide, g.R(-.05f, .5f), Mathf.Sin(b) * .5f * wide), .045f, .015f, 4); }
        }
        foreach (var (c, r) in clumps)
        {
            int n = near ? (int)(52 * r) : (int)(21 * r); float s = near ? .62f : 1.05f;
            for (int i = 0; i < n; i++)
            {   // evenly over a ball, a little inside its skin
                float y = 1 - 2 * (i + .5f) / n, q = Mathf.Sqrt(1 - y * y), a = i * 2.39996f + r * 9; var d = new Vector3(Mathf.Cos(a) * q, y * .86f, Mathf.Sin(a) * q); if (d.Y < -.72f) continue; var p = c + d * r * g.R(.62f, 1.0f); var o = (p - heart) * new Vector3(1, 1.15f, 1) + d * .5f + new Vector3(0, .35f, 0);
                var n1 = d + new Vector3(g.R(-.7f, .7f), g.R(-.5f, .7f), g.R(-.7f, .7f)); var stem = (d * .7f + new Vector3(g.R(-.8f, .8f), g.R(-.6f, .8f), g.R(-.8f, .8f))).Normalized(); if (Math.Abs(stem.Dot(n1.Normalized())) > .93f) stem = stem.Cross(Vector3.Right).Normalized(); float z = s * g.R(.8f, 1.2f); g.Card(p - stem * z * .5f, n1, stem, new(z, z), o, 1);
            }
        }
        return g.Done();
    }
    static ArrayMesh Conifer(int kind, bool near)
    {   // a straight trunk and whorls of drooping branches, shorter towards the top
        var g = new Build(kind + 20); const float H = 9.9f; g.Limb(new(0, -.4f, 0), new(0, H * .55f, 0), .15f, .075f, near ? 8 : 5); g.Limb(new(0, H * .55f, 0), new(0, H * .985f, 0), .075f, .012f, near ? 6 : 4); int whorls = near ? 21 : 14, arms = near ? 8 : 7; float slim = kind == Broad ? 1 : .8f;
        for (int i = 0; i < whorls; i++)
        {
            float f = i / (whorls - 1f), y = 1.05f + (H - 1.35f) * MathF.Pow(f, .93f), w = (1.62f * MathF.Pow(1 - f, .82f) + .10f) * slim, turn = g.R(0, 6.28f);
            for (int k = 0; k < arms; k++)
            {
                float a = turn + k * Mathf.Tau / arms + g.R(-.18f, .18f), l = w * g.R(.82f, 1.12f), droop = .34f * (1 - f) + g.R(-.06f, .08f); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var stem = (d - new Vector3(0, droop / 2.2f * 2.2f, 0)); var o = d + new Vector3(0, .55f, 0);
                // the card lies along the branch; its width across. (x and z grow with the tree's radius, y doesn't.)
                // two to a branch, like a roof: a flat one is a line when you look at it from the side
                var side = new Vector3(-d.Z, 0, d.X); var n = side.Cross(stem).Normalized(); if (n.Y < 0) n = -n; float len = l * 1.08f, wd = l * (near ? .74f : .92f) + .20f;
                for (int q = -1; q <= 1; q += 2) g.Card(new Vector3(0, y + g.R(-.12f, .12f), 0) + d * .03f, n + side * q * g.R(.55f, .95f), stem + new Vector3(0, g.R(-.10f, .10f), 0), new(wd, len * g.R(.9f, 1.05f)), o + side * q * .35f, .6f);
            }
        }
        g.Card(new(0, H - 1.0f, 0), Vector3.Forward, Vector3.Up, new(.32f, 1.25f), Vector3.Up, .3f); g.Card(new(0, H - 1.0f, 0), Vector3.Right, Vector3.Up, new(.32f, 1.25f), Vector3.Up, .3f); return g.Done();
    }
    static ArrayMesh Solid(bool pine)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        void V(Vector3 p, Vector3 n, float k, bool wood) { st.SetNormal(n.Normalized()); st.SetUV(new Vector2(p.X, p.Y)); st.SetUV2(new Vector2(wood ? 1 : 0, 0)); st.SetColor(new Color(k, k, k)); st.AddVertex(p); }
        void Cone(float r0, float y0, float r1, float y1, int k, float shade, bool wood) { for (int i = 0; i < k; i++) { float a = i * Mathf.Tau / k, b = (i + 1) * Mathf.Tau / k; Vector3 A = new(Mathf.Cos(a), 0, Mathf.Sin(a)), B = new(Mathf.Cos(b), 0, Mathf.Sin(b)), u = new(0, .5f, 0), l0 = A * r0 + Vector3.Up * y0, l1 = B * r0 + Vector3.Up * y0, h0 = A * r1 + Vector3.Up * y1, h1 = B * r1 + Vector3.Up * y1; V(l0, A + u, shade * .8f, wood); V(h0, A + u, shade, wood); V(h1, B + u, shade, wood); V(l0, A + u, shade * .8f, wood); V(h1, B + u, shade, wood); V(l1, B + u, shade * .8f, wood); } }
        void Ball(Vector3 c, float r, float h, float shade, int seed) { const int K = 9, L = 5; Vector3 D(int i, int j) { float a = j * Mathf.Pi / L, b = (i % K + (j & 1) * .5f) * Mathf.Tau / K, k = 1 + .15f * Mathf.Sin(i % K * 2.7f + j * 4.1f + seed); return new Vector3(Mathf.Sin(a) * Mathf.Cos(b) * k, Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b) * k); } void P(int i, int j) { var d = D(i, j); V(c + new Vector3(d.X * r, d.Y * h, d.Z * r), d + new Vector3(0, .35f, 0), shade * (.82f + .18f * d.Y), false); } for (int j = 0; j < L; j++) for (int i = 0; i < K; i++) { P(i, j); P(i, j + 1); P(i + 1, j + 1); P(i, j); P(i + 1, j + 1); P(i + 1, j); } }
        if (pine) { Cone(.16f, 0, .1f, 2, 5, 1, true); for (int k = 0; k < 4; k++) { float y = 1.0f + k * 2.05f; Cone(1.5f - k * .34f, y, .10f, y + 3.0f, 8, .82f, false); } }
        else { Cone(.18f, 0, .1f, 2.2f, 5, 1, true); Ball(new(0, 2.95f, 0), 1.28f, 1.05f, .82f, 1); Ball(new(-.5f, 3.35f, .35f), .85f, .72f, .92f, 2); Ball(new(.6f, 3.0f, -.4f), .82f, .7f, .86f, 3); }
        return st.Commit();
    }

    // ---- the two sprays, drawn once at the start
    const int N = 512;
    sealed class Canvas
    {
        public readonly float[] A = new float[N * N], K = new float[N * N];
        /// A leaf or a needle: from a, along d, so long and so wide, of a brightness; with a rib down its middle if it is wide enough.
        public void Blade(Vector2 a, Vector2 d, float len, float wide, float k)
        {
            d = d.Normalized(); var s = new Vector2(-d.Y, d.X); var c = a + d * len / 2; int R = (int)(len / 2 + wide) + 2;
            for (int y = Math.Max(0, (int)c.Y - R); y < Math.Min(N, (int)c.Y + R); y++) for (int x = Math.Max(0, (int)c.X - R); x < Math.Min(N, (int)c.X + R); x++)
                {
                    var p = new Vector2(x, y) - a; float u = p.Dot(d) / len, v = p.Dot(s); if (u < 0 || u > 1) continue; float w = wide * MathF.Pow(4 * u * (1 - u), .62f) * (1.15f - .45f * u), e = w - Math.Abs(v); if (e < 0) continue;
                    float cover = Math.Min(1, e), rib = wide > 5 && Math.Abs(v) < 1.3f ? 1.16f : 1; int i = y * N + x; A[i] = Math.Max(A[i], cover); K[i] = k * rib * (.86f + .2f * u) * (v > 0 ? 1.05f : .95f);
                }
        }
        public ImageTexture Done(Vector3 warm, Vector3 cool)
        {   // bare places take the mean colour, or every leaf would have a dark rim further off
            var b = new byte[N * N * 4]; double sum = 0; int n = 0; for (int i = 0; i < N * N; i++) if (A[i] > .5f) { sum += K[i]; n++; } float mean = (float)(sum / Math.Max(1, n)); for (int i = 0; i < N * N; i++) { float k = A[i] > 0 ? K[i] : mean; var c = cool.Lerp(warm, Math.Clamp((k - .7f) / .6f, 0, 1)) * k * 127; b[i * 4] = (byte)Math.Clamp(c.X, 0, 255); b[i * 4 + 1] = (byte)Math.Clamp(c.Y, 0, 255); b[i * 4 + 2] = (byte)Math.Clamp(c.Z, 0, 255); b[i * 4 + 3] = (byte)(A[i] * 255); }
            var im = Image.CreateFromData(N, N, false, Image.Format.Rgba8, b); im.GenerateMipmaps(); return ImageTexture.CreateFromImage(im);
        }
    }
    static ImageTexture Spray()
    {
        var c = new Canvas(); var r = new Random(5); float F(float a, float b) => a + (b - a) * (float)r.NextDouble(); var root = new Vector2(N / 2, N - 6);
        for (int t = 0; t < 9; t++)
        {   // twigs from the stem, leaves down both sides of each
            float a = -Mathf.Pi / 2 + (t - 4) * .30f + F(-.08f, .08f), len = N * (.86f - .055f * Math.Abs(t - 4)) * F(.88f, 1f); var d = new Vector2(MathF.Cos(a), MathF.Sin(a)); c.Blade(root, d, len, 3.2f, .55f);
            for (float s = .16f; s < 1; s += .072f) for (int q = -1; q <= 1; q += 2) { float b = a + q * F(.55f, 1.05f); c.Blade(root + d * len * (s + F(-.02f, .02f)), new Vector2(MathF.Cos(b), MathF.Sin(b)), F(44, 66), F(11, 16), F(.66f, 1.22f)); }
            c.Blade(root + d * len * .95f, d, 58, 14, F(.95f, 1.2f));
        }
        return c.Done(new(1.06f, 1.05f, .80f), new(.92f, 1.0f, .96f));
    }
    static ImageTexture Needles()
    {
        var c = new Canvas(); var r = new Random(9); float F(float a, float b) => a + (b - a) * (float)r.NextDouble(); var root = new Vector2(N / 2, N - 2);
        void Twig(Vector2 p, float a, float len, float wide) { var d = new Vector2(MathF.Cos(a), MathF.Sin(a)); for (float s = 0; s < 1; s += 5.0f / len) for (int q = -1; q <= 1; q += 2) { float b = a + q * F(.45f, .85f); c.Blade(p + d * len * s, new Vector2(MathF.Cos(b), MathF.Sin(b)), F(.7f, 1.05f) * wide * (1.1f - .55f * s), F(2.1f, 3.0f), F(.66f, 1.2f)); } c.Blade(p, d, len, 2.6f, .5f); }
        Twig(root, -Mathf.Pi / 2, N * .95f, 46); for (float s = .10f; s < .90f; s += .085f) for (int q = -1; q <= 1; q += 2) Twig(root + new Vector2(0, -N * .95f * s), -Mathf.Pi / 2 + q * F(.80f, 1.0f), N * .47f * (1.04f - s * .92f) * F(.88f, 1.05f), 32);
        return c.Done(new(1.02f, 1.05f, .90f), new(.88f, 1.0f, .98f));
    }
}
