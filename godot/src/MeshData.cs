using System;
using System.Runtime.InteropServices;
using Godot;
using GArray = Godot.Collections.Array;

namespace PortMeridian;

/// Turns the game's packed bytes (mesh.js, gltf.js, tree-instances.js) into Godot's arrays, off the main thread.
/// The game has z up and 0.1 m to a unit: (x, y, z) becomes (x, z, y) * 0.1.
public static class MeshData
{
    public const float S = .1f;
    static float F(ReadOnlySpan<byte> b, int at) => MemoryMarshal.Read<float>(b[at..]);
    static float N(byte b) => Math.Max((sbyte)b / 127f, -1f);

    // CUSTOM0: texture layer, mode, glow, night · CUSTOM1: material, style and tone, tag, facing
    // CUSTOM2: the building's centre (2), how far to the side, depth bias · CUSTOM3: the tag's last two bytes, a normal at all or not
    public const long Format = (long)(RenderingServer.ArrayFormat.FormatVertex | RenderingServer.ArrayFormat.FormatNormal | RenderingServer.ArrayFormat.FormatColor | RenderingServer.ArrayFormat.FormatTexUV | RenderingServer.ArrayFormat.FormatIndex
        | RenderingServer.ArrayFormat.FormatCustom0 | RenderingServer.ArrayFormat.FormatCustom1 | RenderingServer.ArrayFormat.FormatCustom2 | RenderingServer.ArrayFormat.FormatCustom3)
        | (long)RenderingServer.ArrayCustomFormat.Rgba8Unorm << 13 | (long)RenderingServer.ArrayCustomFormat.Rgba8Unorm << 16 | (long)RenderingServer.ArrayCustomFormat.RgbaFloat << 19 | (long)RenderingServer.ArrayCustomFormat.Rgba8Unorm << 22;

    public static Built World(byte[] v, int[] idx, int nv, int opaque, bool obj)
    {
        int q = obj ? 56 : 40; var r = new Built { Triangles = idx.Length / 3 };
        r.Opaque = Part(v, idx, 0, opaque, nv, q, obj); r.Trans = Part(v, idx, opaque, idx.Length, nv, q, obj); return r;
    }
    static GArray Part(byte[] v, int[] idx, int from, int to, int nv, int q, bool obj)
    {
        int ni = to - from; if (ni <= 0) return null;
        var map = new int[nv]; var use = new int[Math.Min(nv, ni)]; int n = 0; var I = new int[ni];
        for (int k = 0; k < ni; k++) { int i = idx[from + k]; if (map[i] == 0) { use[n++] = i; map[i] = n; } I[k] = map[i] - 1; }
        var P = new Vector3[n]; var O = new Vector3[n]; var C = new Color[n]; var U = new Vector2[n]; var c0 = new byte[n * 4]; var c1 = new byte[n * 4]; var c2 = new float[n * 4]; var c3 = new byte[n * 4];
        for (int k = 0; k < n; k++)
        {
            var b = v.AsSpan(use[k] * q, q);
            P[k] = new(F(b, 0) * S, F(b, 8) * S, F(b, 4) * S); U[k] = new(F(b, 12), F(b, 16));
            var w = new Vector3(N(b[32]), N(b[34]), N(b[33])); bool any = w.LengthSquared() > .1f; O[k] = any ? w.Normalized() : Vector3.Up;
            C[k] = Color.Color8(b[20], b[21], b[22], b[23]);
            c0[k * 4] = b[24]; c0[k * 4 + 1] = b[25]; c0[k * 4 + 2] = b[26]; c0[k * 4 + 3] = b[27];
            c1[k * 4] = b[28]; c1[k * 4 + 1] = b[29]; c2[k * 4 + 3] = F(b, 36); c3[k * 4 + 2] = (byte)(any ? 255 : 0);
            if (obj) { c1[k * 4 + 2] = b[48]; c1[k * 4 + 3] = b[49]; c2[k * 4] = F(b, 40) * S; c2[k * 4 + 1] = F(b, 44) * S; c2[k * 4 + 2] = F(b, 52); c3[k * 4] = b[50]; c3[k * 4 + 1] = b[51]; }
        }
        var a = new GArray(); a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex] = P; a[(int)Mesh.ArrayType.Normal] = O; a[(int)Mesh.ArrayType.Color] = C; a[(int)Mesh.ArrayType.TexUV] = U; a[(int)Mesh.ArrayType.Index] = I;
        a[(int)Mesh.ArrayType.Custom0] = c0; a[(int)Mesh.ArrayType.Custom1] = c1; a[(int)Mesh.ArrayType.Custom2] = c2; a[(int)Mesh.ArrayType.Custom3] = c3; return a;
    }

    /// One part of a vehicle's model (24 bytes a vertex).
    public static GArray Model(ModelData m, int first, int count)
    {
        var map = new System.Collections.Generic.Dictionary<int, int>(); var I = new int[count]; var use = new System.Collections.Generic.List<int>();
        for (int k = 0; k < count; k++) { int i = m.I[first + k]; if (!map.TryGetValue(i, out int j)) { map[i] = j = use.Count; use.Add(i); } I[k] = j; }
        int n = use.Count; var P = new Vector3[n]; var O = new Vector3[n]; var C = new Color[n]; var U = new Vector2[n];
        for (int k = 0; k < n; k++)
        {
            var b = m.V.AsSpan(use[k] * 24, 24); P[k] = new(F(b, 0) * S, F(b, 8) * S, F(b, 4) * S); O[k] = new Vector3(N(b[12]), N(b[14]), N(b[13])).Normalized(); C[k] = Color.Color8(b[16], b[17], b[18], b[19]);
            U[k] = new((float)MemoryMarshal.Read<Half>(b[20..]), (float)MemoryMarshal.Read<Half>(b[22..]));
        }
        var a = new GArray(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = P; a[(int)Mesh.ArrayType.Normal] = O; a[(int)Mesh.ArrayType.Color] = C; a[(int)Mesh.ArrayType.TexUV] = U; a[(int)Mesh.ArrayType.Index] = I; return a;
    }

    /// A tile's trees as MultiMesh rows (transform and colour, 16 floats each), conifers first.
    public static Built Trees(byte[] d, int n)
    {
        var f = new float[n * 16]; int conifers = 0;
        for (int i = 0; i < n; i++)
        {
            var b = d.AsSpan(i * 64, 64); float x = F(b, 0), y = F(b, 4), z = F(b, 8), r = F(b, 12); bool con = ((int)F(b, 16) & 1) != 0; if (con) conifers++;
            float h = Hash(x, y), w = r * S * (.94f + .12f * h), up = con ? 1f + .1f * (h - .5f) : 1f, turn = h * 40, c = MathF.Cos(turn) * w, s = MathF.Sin(turn) * w; int o = i * 16;
            // (a conifer keeps its height whatever its radius; a broadleaf's crown grows upwards with it: tree-instances.js)
            f[o] = c; f[o + 2] = s; f[o + 3] = x * S; f[o + 5] = con ? up : r * S; f[o + 7] = z * S; f[o + 8] = -s; f[o + 10] = c; f[o + 11] = y * S;
            float t = .86f + .28f * Hash(y, x); f[o + 12] = t * (.96f + .1f * h); f[o + 13] = t; f[o + 14] = t * .97f; f[o + 15] = 1;
        }
        return new Built { Trees = f, TreeCounts = [conifers, n - conifers] };
    }
    static float Hash(float x, float y) { float v = MathF.Sin(x * 12.9898f + y * 78.233f) * 43758.547f; return v - MathF.Floor(v); }

    /// The two trees, a simple solid of each: 0 a conifer (radius 1, true height), 1 a broadleaf (all in radii).
    public static ArrayMesh Tree(bool conifer)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); st.SetSmoothGroup(uint.MaxValue);
        void Tri(Vector3 a, Vector3 b, Vector3 c, Color col) { var m = (b - a).Cross(c - a); if (m.LengthSquared() < 1e-12f) return; m = -m.Normalized(); foreach (var p in new[] { a, b, c }) { st.SetColor(col); st.SetNormal(m); st.AddVertex(p); } }
        void Ring(float r0, float y0, float r1, float y1, int k, Color col, float turn = 0) { for (int i = 0; i < k; i++) { float a = (i + turn) * Mathf.Tau / k, b = (i + 1 + turn) * Mathf.Tau / k; Vector3 A = new(Mathf.Cos(a), 0, Mathf.Sin(a)), B = new(Mathf.Cos(b), 0, Mathf.Sin(b)), u0 = Vector3.Up * y0, u1 = Vector3.Up * y1; Tri(A * r0 + u0, A * r1 + u1, B * r1 + u1, col); Tri(A * r0 + u0, B * r1 + u1, B * r0 + u0, col); } }
        void Ball(Vector3 c, float r, float h, Color col, int seed) { const int K = 8, L = 5; Vector3 P(int i, int j) { float a = j * Mathf.Pi / L, b = (i % K + (j & 1) * .5f) * Mathf.Tau / K, k = 1 + .13f * Mathf.Sin(i % K * 2.7f + j * 4.1f + seed); return c + new Vector3(Mathf.Sin(a) * Mathf.Cos(b) * r * k, Mathf.Cos(a) * h, Mathf.Sin(a) * Mathf.Sin(b) * r * k); } for (int j = 0; j < L; j++) for (int i = 0; i < K; i++) { Tri(P(i, j), P(i + 1, j), P(i + 1, j + 1), col); Tri(P(i, j), P(i + 1, j + 1), P(i, j + 1), col); } }
        Color bark = Color.Color8(0x5f, 0x4a, 0x36), leaf = Color.Color8(0x34, 0x63, 0x4a), light = Color.Color8(0x4d, 0x7d, 0x52), pine = Color.Color8(0x2e, 0x5a, 0x3f), pine2 = Color.Color8(0x3a, 0x6b, 0x4a);
        if (conifer) { Ring(.17f, 0, .1f, 3.4f, 6, bark); for (int k = 0; k < 5; k++) { float w = 1.5f - k * .27f, y = 1.1f + k * 1.4f; Ring(w, y, .06f, y + 3.1f, 9, k == 3 ? pine2 : pine, k * .37f); Ring(w, y, .1f, y + .35f, 9, pine, k * .37f); } }
        else { Ring(.17f, 0, .1f, 2.6f, 6, bark); Ball(new(0, 2.9f, 0), 1.3f, 1.1f, leaf, 1); Ball(new(-.45f, 3.35f, .3f), .9f, .75f, light, 2); Ball(new(.55f, 3.05f, -.35f), .85f, .7f, leaf.Lerp(light, .5f), 3); }
        return st.Commit();
    }
}
