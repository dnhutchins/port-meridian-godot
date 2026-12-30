using System;
using System.Collections.Generic;
using Godot;
using RS = Godot.RenderingServer;

namespace PortMeridian;

/// Everyone: the game works out how each stands (people.js, gait.js) and says it as 21 bones; people.gdshaderinc bends the figure. A garment or a
/// head is a mesh, and all who wear it are drawn together, as rows of a MultiMesh; the bones are in a texture, a line for each person.
public sealed class People
{
    sealed class Part { public Rid Mesh; public Batch Near, Far; }
    sealed class Batch { public Rid Multi, Inst; public float[] Buf = []; public int N, Cap, Shown = -1; public bool Casts; }
    const int F = GameThread.PersonFloats, Wide = 72, Shadows = 1400; const float S = MeshData.S;   // Wide: 63 rows of bones and 9 colours; Shadows: who is nearer casts one (game units)

    readonly Rid scenario; readonly ShaderMaterial skin; readonly Dictionary<int, Part> parts = []; readonly List<Batch> used = []; readonly Dictionary<long, int> before = []; readonly Dictionary<int, int> seen = [];
    Image image; ImageTexture bones; byte[] bytes = []; float[] rows = []; int high;

    public People(Rid scenario) { this.scenario = scenario; skin = World.Made("shader_type spatial;\nrender_mode cull_disabled, skip_vertex_transform;\n#include \"res://shaders/people.gdshaderinc\"\n"); Room(32); }
    void Room(int n) { if (n <= high) return; high = Math.Max(n, high * 2); rows = new float[high * Wide * 4]; bytes = new byte[rows.Length * 4]; image = Image.CreateEmpty(Wide, high, false, Image.Format.Rgbaf); bones = ImageTexture.CreateFromImage(image); skin.SetShaderParameter("bones", bones); }
    public void Add(int id, Godot.Collections.Array a) { var p = parts[id] = new Part { Mesh = RS.MeshCreate() }; RS.MeshAddSurfaceFromArrays(p.Mesh, RS.PrimitiveType.Triangles, a, null, null, (RS.ArrayFormat)MeshData.PersonFormat); a.Dispose(); RS.MeshSurfaceSetMaterial(p.Mesh, 0, skin.GetRid()); }

    Batch New(Rid mesh, bool casts)
    {
        var b = new Batch { Casts = casts, Multi = RS.MultimeshCreate() }; RS.MultimeshSetMesh(b.Multi, mesh); b.Inst = RS.InstanceCreate2(b.Multi, scenario); RS.InstanceSetLayerMask(b.Inst, Rain.NoCover);
        RS.InstanceSetCustomAabb(b.Inst, new Aabb(new Vector3(-9000, -2000, -9000), new Vector3(18000, 8000, 18000))); if (!casts) RS.InstanceGeometrySetCastShadowsSetting(b.Inst, RS.ShadowCastingSetting.Off); used.Add(b); return b;
    }

    public void Show(Step a, Step b, float t)
    {
        int n = b.Np / F; foreach (var u in used) u.N = 0; if (n > 0) Room(n); before.Clear(); seen.Clear(); for (int i = 0; i < a.Np; i += F) before[Key(a.People[i])] = i; seen.Clear();
        float sx = (float)(a.Ox - b.Ox), sy = (float)(a.Oy - b.Oy), cx = (float)(b.H[3] - b.Ox), cy = (float)(b.H[4] - b.Oy); Span<Vector3> at = n <= 512 ? stackalloc Vector3[n] : new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            var q = b.People.AsSpan(i * F, F); var o = rows.AsSpan(i * Wide * 4, Wide * 4); var p = new Vector3(q[1], q[2], q[3]); bool two = false; ReadOnlySpan<float> w = default;
            if (before.TryGetValue(Key(q[0]), out int k)) { w = a.People.AsSpan(k, F); var was = new Vector3(w[1] + sx, w[2] + sy, w[3]); two = was.DistanceSquaredTo(p) < 60 * 60; if (two) p = was.Lerp(p, t); }   // (further than that in a step: somebody else, or put elsewhere)
            if (two) for (int j = 0; j < 252; j++) o[j] = w[5 + j] + (q[5 + j] - w[5 + j]) * t; else q.Slice(5, 252).CopyTo(o);
            for (int j = 0; j < 9; j++) { o[252 + j * 4] = q[257 + j * 3]; o[253 + j * 4] = q[258 + j * 3]; o[254 + j * 4] = q[259 + j * 3]; o[255 + j * 4] = 1; }
            at[i] = p;
        }
        if (n > 0) { Buffer.BlockCopy(rows, 0, bytes, 0, n * Wide * 16); image.SetData(Wide, high, false, Image.Format.Rgbaf, bytes); bones.Update(image); }
        for (int i = 0; i < b.Nw; i += 2)
        {
            int who = b.Wear[i]; if (!parts.TryGetValue(b.Wear[i + 1], out var part)) continue; var p = at[who]; bool near = Math.Abs(p.X - cx) < Shadows && Math.Abs(p.Y - cy) < Shadows; var u = near ? part.Near ??= New(part.Mesh, true) : part.Far ??= New(part.Mesh, false);
            Row(u, p.X * S, p.Z * S, p.Y * S, who, b.People[who * F + 4]);
        }
        var box = new Aabb(new Vector3((cx - Shadows) * S - 5, (float)b.H[5] * S - 120, (cy - Shadows) * S - 5), new Vector3(2 * Shadows * S + 10, 200, 2 * Shadows * S + 10));   // (one box round everybody would spoil the shadow map's depth)
        foreach (var u in used) { if (u.Casts && u.N > 0) RS.InstanceSetCustomAabb(u.Inst, box); if (u.N > 0) RS.MultimeshSetBuffer(u.Multi, u.Buf); if (u.N != u.Shown) { u.Shown = u.N; RS.MultimeshSetVisibleInstances(u.Multi, u.N); RS.InstanceSetVisible(u.Inst, u.N > 0); } }
    }
    long Key(float who) { int k = (int)who, n = seen.GetValueOrDefault(k); seen[k] = n + 1; return ((long)k << 8) + n; }   // (two of the same number, a driver and somebody on foot: the first and the second)
    static void Row(Batch u, float x, float y, float z, int who, float fade)
    {
        if (u.N >= u.Cap) { u.Cap = Math.Max(4, u.Cap * 2); Array.Resize(ref u.Buf, u.Cap * 16); RS.MultimeshAllocateData(u.Multi, u.Cap, RS.MultimeshTransformFormat.Transform3D, false, true); u.Shown = -1; }
        var o = u.Buf.AsSpan(u.N++ * 16, 16); o.Clear(); o[0] = o[5] = o[10] = 1; o[3] = x; o[7] = y; o[11] = z; o[12] = who; o[13] = fade;
    }

    /// While the game loads (Main.Warm): somebody there, so that the shader is made then. Nobody has any bones yet: a point.
    Batch first; Rid dummy;
    public void Warm(Vector3? at)
    {
        if (at is not { } p) { if (first != null) { used.Remove(first); RS.FreeRid(first.Inst); RS.FreeRid(first.Multi); RS.FreeRid(dummy); first = null; } return; } if (first != null) return;
        var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); var four = new byte[12]; a[(int)Mesh.ArrayType.Vertex] = new Vector3[3]; a[(int)Mesh.ArrayType.Normal] = new[] { Vector3.Up, Vector3.Up, Vector3.Up }; a[(int)Mesh.ArrayType.Color] = new Color[3]; a[(int)Mesh.ArrayType.Custom0] = four; a[(int)Mesh.ArrayType.Custom1] = four; a[(int)Mesh.ArrayType.Custom2] = four; a[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2 };
        dummy = RS.MeshCreate(); RS.MeshAddSurfaceFromArrays(dummy, RS.PrimitiveType.Triangles, a, null, null, (RS.ArrayFormat)MeshData.PersonFormat); a.Dispose(); RS.MeshSurfaceSetMaterial(dummy, 0, skin.GetRid());
        first = New(dummy, true); used.Remove(first); Row(first, p.X, p.Y, p.Z, 0, 1); RS.InstanceSetCustomAabb(first.Inst, new Aabb(p - Vector3.One, Vector3.One * 2)); RS.MultimeshSetBuffer(first.Multi, first.Buf); RS.MultimeshSetVisibleInstances(first.Multi, 1);
    }
    public void Clear() { Warm(null); foreach (var u in used) { RS.FreeRid(u.Inst); RS.FreeRid(u.Multi); } used.Clear(); foreach (var p in parts.Values) RS.FreeRid(p.Mesh); parts.Clear(); }
}
