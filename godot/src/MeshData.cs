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
        // what is drawn a little nearer than it is (markings, signs: a bias) apart from the rest: close by its depth is worked out per pixel, and the
        // card can't skip what is hidden behind something else while a shader may still move it
        int[] order = idx; int flat = 0; for (int k = 0; k < opaque; k += 3) if (F(v.AsSpan(idx[k] * q, q), 36) == 0) flat += 3;
        if (flat > 0 && flat < opaque) { order = Rent<int>(count); int a = 0, b = flat; for (int k = 0; k < opaque; k += 3) { bool f = F(v.AsSpan(idx[k] * q, q), 36) == 0; int to = f ? a : b; order[to] = idx[k]; order[to + 1] = idx[k + 1]; order[to + 2] = idx[k + 2]; if (f) a += 3; else b += 3; } }
        r.Opaque = Part(v, order, 0, flat, nv, q, obj); r.Lifted = Part(v, order, flat, opaque, nv, q, obj); if (order != idx) System.Buffers.ArrayPool<int>.Shared.Return(order); r.Trans = Part(v, idx, opaque, count, nv, q, obj); return r;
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

    /// One triangle without any size, in the world's format: to have a shader made before it is wanted.
    public static GArray Point() { var a = new GArray(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = new Vector3[3]; a[(int)Mesh.ArrayType.Normal] = new[] { Vector3.Up, Vector3.Up, Vector3.Up }; a[(int)Mesh.ArrayType.Color] = new Color[3]; a[(int)Mesh.ArrayType.TexUV] = new Vector2[3]; a[(int)Mesh.ArrayType.Custom0] = new byte[12]; a[(int)Mesh.ArrayType.Custom1] = new byte[12]; a[(int)Mesh.ArrayType.Custom2] = new float[12]; a[(int)Mesh.ArrayType.Custom3] = new byte[12]; a[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2 }; return a; }
    /// A part of a person (a garment, a head): as it stands in the file, in the game's own axes and tenths of a metre, with its bones; the shader bends it.
    public const long PersonFormat = (long)(RenderingServer.ArrayFormat.FormatVertex | RenderingServer.ArrayFormat.FormatNormal | RenderingServer.ArrayFormat.FormatColor | RenderingServer.ArrayFormat.FormatIndex | RenderingServer.ArrayFormat.FormatCustom0 | RenderingServer.ArrayFormat.FormatCustom1 | RenderingServer.ArrayFormat.FormatCustom2)
        | (long)RenderingServer.ArrayCustomFormat.Rgba8Unorm << 13 | (long)RenderingServer.ArrayCustomFormat.Rgba8Unorm << 16 | (long)RenderingServer.ArrayCustomFormat.Rgba8Unorm << 19;
    public static GArray Person(ModelData m, int first, int count)
    {
        var map = new System.Collections.Generic.Dictionary<int, int>(); var I = new int[count]; var use = new System.Collections.Generic.List<int>();
        for (int k = 0; k < count; k++) { int i = m.I[first + k]; if (!map.TryGetValue(i, out int j)) { map[i] = j = use.Count; use.Add(i); } I[k] = j; }
        int n = use.Count; var P = new Vector3[n]; var O = new Vector3[n]; var C = new Color[n]; var B = new byte[n * 4]; var W = new byte[n * 4]; var X = new byte[n * 4];
        for (int k = 0; k < n; k++)
        {
            var b = m.V.AsSpan(use[k] * 28, 28); P[k] = new(F(b, 0), F(b, 4), F(b, 8)); O[k] = new Vector3(N(b[12]), N(b[13]), N(b[14])).Normalized(); C[k] = Color.Color8(b[16], b[17], b[18]);
            b.Slice(20, 4).CopyTo(B.AsSpan(k * 4)); b.Slice(24, 4).CopyTo(W.AsSpan(k * 4)); X[k * 4] = b[15]; X[k * 4 + 1] = (byte)(255 - b[19]);   // the colour it takes, and what it is made of
        }
        var a = new GArray(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = P; a[(int)Mesh.ArrayType.Normal] = O; a[(int)Mesh.ArrayType.Color] = C; a[(int)Mesh.ArrayType.Custom0] = B; a[(int)Mesh.ArrayType.Custom1] = W; a[(int)Mesh.ArrayType.Custom2] = X; a[(int)Mesh.ArrayType.Index] = I; return a;
    }

    /// A tile's trees as MultiMesh rows (transform and colour, 16 floats each), conifers first.
    /// A tile's trees, sorted by which of the five they are (Trees.cs).
    public static Built Trees(byte[] d, int n)
    {
        var at = new int[PortMeridian.Trees.Kinds + 1]; var kind = new byte[n];
        for (int i = 0; i < n; i++) { var b = d.AsSpan(i * 64, 64); kind[i] = (byte)PortMeridian.Trees.Kind(Hash(F(b, 4), F(b, 0) + 3), ((int)F(b, 16) & 1) != 0); at[kind[i] + 1]++; }
        for (int k = 0; k < PortMeridian.Trees.Kinds; k++) at[k + 1] += at[k]; var put = (int[])at.Clone(); var f = new float[n * 16];
        for (int i = 0; i < n; i++)
        {
            var b = d.AsSpan(i * 64, 64); float x = F(b, 0), y = F(b, 4), z = F(b, 8), r = F(b, 12); bool con = kind[i] >= PortMeridian.Trees.Broad; int o = put[kind[i]]++ * 16;
            float h = Hash(x, y), w = r * S * (.94f + .12f * h), up = con ? .92f + .2f * h : r * S * (.92f + .16f * Hash(y, x)), turn = h * 40, c = MathF.Cos(turn) * w, s = MathF.Sin(turn) * w;
            // (a conifer keeps its height whatever its radius; a broadleaf's crown grows upwards with it: tree-instances.js)
            f[o] = c; f[o + 2] = s; f[o + 3] = x * S; f[o + 5] = up; f[o + 7] = z * S; f[o + 8] = -s; f[o + 10] = c; f[o + 11] = y * S; var t = PortMeridian.Trees.Tint(Hash(y, x), Hash(x + 7, y), con); f[o + 12] = t.R; f[o + 13] = t.G; f[o + 14] = t.B; f[o + 15] = 1;
        }
        return new Built { Trees = f, TreeCounts = at };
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
}
