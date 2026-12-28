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

    public static Built World(byte[] v, int[] idx, int count, int nv, int opaque, bool obj)
    {
        int q = obj ? 56 : 40; var r = new Built { Triangles = count / 3 };
        r.Opaque = Part(v, idx, 0, opaque, nv, q, obj); r.Trans = Part(v, idx, opaque, count, nv, q, obj); return r;
    }
    static T[] Rent<T>(int n) => System.Buffers.ArrayPool<T>.Shared.Rent(n);
    static GArray Part(byte[] v, int[] idx, int from, int to, int nv, int q, bool obj)
    {
        int ni = to - from; if (ni <= 0) return null;
        var map = Rent<int>(nv); Array.Clear(map, 0, nv); var use = Rent<int>(Math.Min(nv, ni)); int n = 0; var I = Rent<int>(ni);
        for (int k = 0; k < ni; k++) { int i = idx[from + k]; if (map[i] == 0) { use[n++] = i; map[i] = n; } I[k] = map[i] - 1; }
        var P = Rent<Vector3>(n); var O = Rent<Vector3>(n); var C = Rent<Color>(n); var U = Rent<Vector2>(n); var c0 = Rent<byte>(n * 4); var c1 = Rent<byte>(n * 4); var c2 = Rent<float>(n * 4); var c3 = Rent<byte>(n * 4); Array.Clear(c1, 0, n * 4); Array.Clear(c2, 0, n * 4); Array.Clear(c3, 0, n * 4);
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
        void Put<T>(Mesh.ArrayType t, Variant x, T[] lent) { a[(int)t] = x; x.Dispose(); System.Buffers.ArrayPool<T>.Shared.Return(lent); }
        Put(Mesh.ArrayType.Vertex, Variant.CreateFrom(P.AsSpan(0, n)), P); Put(Mesh.ArrayType.Normal, Variant.CreateFrom(O.AsSpan(0, n)), O); Put(Mesh.ArrayType.Color, Variant.CreateFrom(C.AsSpan(0, n)), C); Put(Mesh.ArrayType.TexUV, Variant.CreateFrom(U.AsSpan(0, n)), U); Put(Mesh.ArrayType.Index, Variant.CreateFrom(I.AsSpan(0, ni)), I);
        Put(Mesh.ArrayType.Custom0, Variant.CreateFrom(c0.AsSpan(0, n * 4)), c0); Put(Mesh.ArrayType.Custom1, Variant.CreateFrom(c1.AsSpan(0, n * 4)), c1); Put(Mesh.ArrayType.Custom2, Variant.CreateFrom(c2.AsSpan(0, n * 4)), c2); Put(Mesh.ArrayType.Custom3, Variant.CreateFrom(c3.AsSpan(0, n * 4)), c3);
        System.Buffers.ArrayPool<int>.Shared.Return(map); System.Buffers.ArrayPool<int>.Shared.Return(use); return a;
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

    /// A shape of a far block (far-instances.js, 8 floats a corner), or, for the lamps, a square.
    public static GArray Shape(byte[] v, int nv, int[] idx)
    {
        var P = new Vector3[nv]; var c = new float[nv * 4]; var U = new Vector2[nv];
        for (int i = 0; i < nv; i++) { var b = v.AsSpan(i * 32, 32); P[i] = new(F(b, 0), F(b, 4), F(b, 8)); U[i] = new(F(b, 12), 0); for (int k = 0; k < 4; k++) c[i * 4 + k] = F(b, 16 + k * 4); }
        var a = new GArray(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = P; a[(int)Mesh.ArrayType.TexUV] = U; a[(int)Mesh.ArrayType.Custom0] = c; a[(int)Mesh.ArrayType.Index] = idx; return a;
    }
    public const long ShapeFormat = (long)(RenderingServer.ArrayFormat.FormatVertex | RenderingServer.ArrayFormat.FormatTexUV | RenderingServer.ArrayFormat.FormatIndex | RenderingServer.ArrayFormat.FormatCustom0) | (long)RenderingServer.ArrayCustomFormat.RgbaFloat << 13;
    public static GArray Square() { var a = new GArray(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = new Vector3[] { new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0) }; a[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2, 0, 2, 3 }; return a; }

    /// A tile's far blocks as MultiMesh rows. The transform's columns carry the block's measures, which the shader (FAR in
    /// world.gdshaderinc) puts together: width, depth, size · bottom, top, ridge over its base · radius, the windows' shifts · its corner.
    public static Built FarBlocks(byte[] d, int n)
    {
        var f = new float[n * 20]; Vector3 lo = new(1e9f, 1e9f, 1e9f), hi = -lo;
        for (int i = 0; i < n; i++)
        {
            var b = d.AsSpan(i * 64, 64); var o = f.AsSpan(i * 20, 20); float x = F(b, 0), y = F(b, 4), w = F(b, 8), h = F(b, 12), z0 = F(b, 16), z1 = F(b, 20), z = F(b, 24), ex = F(b, 28); int flags = b[57]; bool house = (flags & 4) != 0;
            o[0] = w; o[4] = h; o[8] = F(b, 32); o[1] = z0 - z; o[5] = z1 - z; o[9] = house ? ex : ex - z; o[2] = F(b, 36); o[6] = F(b, 40); o[10] = F(b, 44); o[3] = x * S; o[7] = z * S; o[11] = y * S;
            o[12] = b[48] / 255f; o[13] = b[49] / 255f; o[14] = b[50] / 255f; o[15] = b[51]; o[16] = b[52] / 255f; o[17] = b[53] / 255f; o[18] = b[54] / 255f; o[19] = b[55] + 256 * flags + 4096 * b[56];
            lo = lo.Min(new Vector3(x, z0, y) * S); hi = hi.Max(new Vector3(x + w, z1 + (house ? ex : 0), y + h) * S);
        }
        return new Built { Rows = f, Box = new Aabb(lo, hi - lo), Triangles = n * 10 };
    }
    /// Its street lamps: a place, how soon it is left out far off, a colour.
    public static Built FarLamps(byte[] d, int n)
    {
        var f = new float[n * 20]; Vector3 lo = new(1e9f, 1e9f, 1e9f), hi = -lo;
        for (int i = 0; i < n; i++)
        {
            var b = d.AsSpan(i * 20, 20); var o = f.AsSpan(i * 20, 20); var p = new Vector3(F(b, 0), F(b, 8), F(b, 4)) * S; o[0] = 1; o[5] = 1; o[10] = 1; o[3] = p.X; o[7] = p.Y; o[11] = p.Z; o[12] = b[16] / 255f; o[13] = b[17] / 255f; o[14] = b[18] / 255f; o[15] = 1; o[16] = F(b, 12);
            lo = lo.Min(p); hi = hi.Max(p);
        }
        return new Built { Rows = f, Box = new Aabb(lo, hi - lo).Grow(6), Triangles = n * 2 };
    }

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
