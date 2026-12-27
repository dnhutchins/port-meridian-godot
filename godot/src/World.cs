using System;
using System.Collections.Generic;
using Godot;
using RS = Godot.RenderingServer;

namespace PortMeridian;

/// Everything of the game's that Godot draws: the finished meshes, the trees and the vehicles' parts. Straight to the
/// rendering server: a thousand meshes that come and go need no nodes.
public sealed class World
{
    sealed class Item { public Rid Mesh, Inst, Mesh2, Inst2, Multi, Multi2; public int Kind, Tris; public double Ox, Oy; public bool HasOpaque, HasTrans, Near, Seen, Shown; public Vector4 Param = new(-9, 0, 0, 0); }
    sealed class Prim { public Godot.Collections.Array Arrays; public Rid Mesh; public Batch Solid, Far, Clear; }
    sealed class Batch { public Rid Multi, Inst; public float[] Buf = []; public int Kind, N, Cap, Shown = -1; }

    readonly Rid scenario; readonly Dictionary<int, Item> items = []; readonly Dictionary<int, ModelData> models = []; readonly List<Prim> prims = [null];
    readonly ShaderMaterial[] mats = new ShaderMaterial[12]; ShaderMaterial solid, clear; readonly List<Material> keep = []; ArrayMesh pine, broad; readonly List<Batch> used = [];
    static readonly StringName Inst = "inst"; double ox, oy;
    public int Applied, Triangles, DrawnParts; public int Count => items.Count;
    public World(Rid scenario) { this.scenario = scenario; }

    public void Setup((int size, int layers, byte[] color, byte[] mat) t, GameThread g)
    {
        Texture2DArray Tex(byte[] d) { var l = new Godot.Collections.Array<Image>(); int n = t.size * t.size * 4; for (int i = 0; i < t.layers; i++) { var im = Image.CreateFromData(t.size, t.size, false, Image.Format.Rgba8, d.AsSpan(i * n, n).ToArray()); im.GenerateMipmaps(); l.Add(im); } var a = new Texture2DArray(); a.CreateFromImages(l); return a; }
        var tex = Tex(t.color); var mat = Tex(t.mat);
        ShaderMaterial Make(string file, string mode, params string[] defs)
        {
            var code = $"shader_type spatial;\nrender_mode cull_disabled{mode};\n"; foreach (var d in defs) if (d != "") code += $"#define {d}\n";
            var m = new ShaderMaterial { Shader = new Shader { Code = code + $"#include \"res://shaders/{file}.gdshaderinc\"\n" } }; m.SetShaderParameter("tex", tex); keep.Add(m); return m;
        }
        for (int i = 0; i < 12; i++)
        {   // ground, buildings, props · far or near · solid or see-through
            string[] kind = (i / 4) switch { 0 => ["", ""], 1 => ["OBJ", ""], _ => ["OBJ", "PROP"] }; bool near = (i & 2) != 0, trans = (i & 1) != 0;
            var m = mats[i] = Make("world", trans ? ", depth_draw_never" : "", kind[0], kind[1], near ? "NEARD" : "", trans ? "TRANS" : "");
            m.SetShaderParameter("mat_tex", mat); m.SetShaderParameter("reach_r", new Vector3(g.View, g.DeepR, g.NearR)); m.SetShaderParameter("grass", g.GrassLayer);
        }
        solid = Make("model", ""); clear = Make("model", "", "TRANS"); pine = MeshData.Tree(true); broad = MeshData.Tree(false);
        var bark = new StandardMaterial3D { VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = .95f, MetallicSpecular = .2f }; keep.Add(bark); pine.SurfaceSetMaterial(0, bark); broad.SurfaceSetMaterial(0, bark);
    }
    public bool Ready => solid != null;

    // ---- meshes, in the order the game made and freed them
    public int Take(GameThread g, double ms)
    {
        double until = GameThread.Now + ms / 1000; int done = 0;
        while (g.Ops.TryPeek(out var o) && (o.Work == null || o.Work.IsCompleted)) { g.Ops.TryDequeue(out _); Do(o); Applied++; done++; if (GameThread.Now > until) break; }
        return done;
    }
    void Do(Op o)
    {
        switch (o.Kind)
        {
            case -1: if (items.Remove(o.Id, out var gone)) Drop(gone); return;
            case 100: models[o.Id] = o.Work.Result.Model; return;
            case 101: while (prims.Count <= o.Id) prims.Add(null); prims[o.Id] = new Prim { Arrays = MeshData.Model(models[o.Model], o.First, o.Count) }; return;
        }
        var b = o.Work.Result; var it = new Item { Kind = o.Kind, Ox = o.Ox, Oy = o.Oy, Tris = b.Triangles };
        if (o.Kind == 9)
        {
            for (int k = 0; k < 2; k++)
            {
                int n = b.TreeCounts[k]; if (n == 0) continue; var mm = RS.MultimeshCreate(); RS.MultimeshAllocateData(mm, n, RS.MultimeshTransformFormat.Transform3D, true); RS.MultimeshSetMesh(mm, (k == 0 ? pine : broad).GetRid());
                RS.MultimeshSetBuffer(mm, b.Trees.AsSpan(k == 0 ? 0 : b.TreeCounts[0] * 16, n * 16).ToArray()); var i = RS.InstanceCreate2(mm, scenario); if (k == 0) { it.Multi = mm; it.Inst = i; it.HasOpaque = true; } else { it.Multi2 = mm; it.Inst2 = i; it.HasTrans = true; }
            }
            it.Shown = true;
        }
        else
        {
            Triangles += it.Tris; int m = Math.Min(o.Kind == 3 ? 0 : o.Kind, 2) * 4;
            (Rid, Rid) Part(Godot.Collections.Array a, int mat) { var me = RS.MeshCreate(); RS.MeshAddSurfaceFromArrays(me, RS.PrimitiveType.Triangles, a, null, null, (RS.ArrayFormat)MeshData.Format); RS.MeshSurfaceSetMaterial(me, 0, mats[mat].GetRid()); var i = RS.InstanceCreate2(me, scenario); RS.InstanceSetVisible(i, false); return (me, i); }
            if (b.Opaque != null) { (it.Mesh, it.Inst) = Part(b.Opaque, m); it.HasOpaque = true; if (o.Kind == 0) RS.InstanceGeometrySetCastShadowsSetting(it.Inst, RS.ShadowCastingSetting.Off); }
            if (b.Trans != null) { (it.Mesh2, it.Inst2) = Part(b.Trans, m + 1); it.HasTrans = true; RS.InstanceGeometrySetCastShadowsSetting(it.Inst2, RS.ShadowCastingSetting.Off); }
        }
        items[o.Id] = it; Place(it);
    }
    void Drop(Item it) { if (it.Kind != 9) Triangles -= it.Tris; foreach (var r in new[] { it.Inst, it.Inst2, it.Mesh, it.Mesh2, it.Multi, it.Multi2 }) if (r.IsValid) RS.FreeRid(r); }
    void Place(Item it) { var t = new Transform3D(Basis.Identity, new Vector3((float)((it.Ox - ox) * MeshData.S), 0, (float)((it.Oy - oy) * MeshData.S))); if (it.HasOpaque) RS.InstanceSetTransform(it.Inst, t); if (it.HasTrans) RS.InstanceSetTransform(it.Inst2, t); }

    /// The scene is drawn round an origin that comes along (the game works out where, in doubles).
    public bool Origin(double x, double y) { if (x == ox && y == oy) return false; ox = x; oy = y; foreach (var it in items.Values) Place(it); foreach (var m in mats) m.SetShaderParameter("origin", new Vector2I((int)Math.Round(x / 10000), (int)Math.Round(y / 10000))); return true; }

    public void Show(Step s)
    {
        foreach (var it in items.Values) it.Seen = false;
        for (int i = 0; i < s.Nm; i += GameThread.MeshFloats)
        {
            if (!items.TryGetValue((int)s.Meshes[i], out var it) || it.Kind == 9) continue; it.Seen = true;
            bool near = s.Meshes[i + 1] > .5f; var p = new Vector4(s.Meshes[i + 2], s.Meshes[i + 3], MathF.Round(s.Meshes[i + 4] * 32) / 32, 0);
            if (near != it.Near) { it.Near = near; int m = Math.Min(it.Kind == 3 ? 0 : it.Kind, 2) * 4 + (near ? 2 : 0); if (it.HasOpaque) RS.InstanceSetSurfaceOverrideMaterial(it.Inst, 0, mats[m].GetRid()); if (it.HasTrans) RS.InstanceSetSurfaceOverrideMaterial(it.Inst2, 0, mats[m + 1].GetRid()); }
            if (p != it.Param) { it.Param = p; if (it.HasOpaque) RS.InstanceGeometrySetShaderParameter(it.Inst, Inst, p); if (it.HasTrans) RS.InstanceGeometrySetShaderParameter(it.Inst2, Inst, p); }
        }
        foreach (var it in items.Values) if (it.Kind != 9 && it.Seen != it.Shown) { it.Shown = it.Seen; if (it.HasOpaque) RS.InstanceSetVisible(it.Inst, it.Seen); if (it.HasTrans) RS.InstanceSetVisible(it.Inst2, it.Seen); }
    }
    public void Look(Vector3 cam, float night, Vector2 hide) { foreach (var m in mats) { m.SetShaderParameter("cam", cam); m.SetShaderParameter("night_e", night); m.SetShaderParameter("hide_at", hide); } }

    // ---- the vehicles: where each part is between the last two steps
    readonly Dictionary<int, (int from, int n)> before = [];
    public void Parts(Step a, Step b, float t)
    {
        const int D = GameThread.DrawFloats; before.Clear(); for (int g = 0; g < a.Ng; g += 3) before[a.Groups[g]] = (a.Groups[g + 1], a.Groups[g + 2]);
        Span<float> q = stackalloc float[12]; foreach (var u in used) u.N = 0; DrawnParts = b.Nd / D; float cx = (float)(b.H[3] - b.Ox), cy = (float)(b.H[4] - b.Oy), sx = (float)(a.Ox - b.Ox), sy = (float)(a.Oy - b.Oy), S = MeshData.S;
        for (int g = 0; g < b.Ng; g += 3)
        {
            int from = b.Groups[g + 1], n = b.Groups[g + 2], old = before.TryGetValue(b.Groups[g], out var e) && e.n == n ? e.from : -1;
            for (int k = 0; k < n; k++)
            {
                int i = (from + k) * D; var d = b.Draws.AsSpan(i, D); int id = (int)d[0]; if (id >= prims.Count || prims[id] == null) continue; var p = prims[id];
                d.Slice(1, 12).CopyTo(q);
                if (old >= 0) { var w = a.Draws.AsSpan((old + k) * D, D); if (w[0] == d[0]) { float jump = MathF.Abs(w[1] + sx - d[1]) + MathF.Abs(w[2] + sy - d[2]); if (jump < 200) for (int j = 0; j < 12; j++) { float v = w[1 + j] + (j == 0 ? sx : j == 1 ? sy : 0); q[j] = v + (q[j] - v) * t; } } }
                var bt = d[18] < .985f ? p.Clear ??= New(p, 2) : MathF.Abs(q[0] - cx) < Near && MathF.Abs(q[1] - cy) < Near ? p.Solid ??= New(p, 0) : p.Far ??= New(p, 1);
                if (bt.N >= bt.Cap) { bt.Cap = Math.Max(4, bt.Cap * 2); Array.Resize(ref bt.Buf, bt.Cap * 20); RS.MultimeshAllocateData(bt.Multi, bt.Cap, RS.MultimeshTransformFormat.Transform3D, true, true); bt.Shown = -1; }
                var o = bt.Buf.AsSpan(bt.N++ * 20, 20);
                // columns: forward, up, right; rows: x, up, y
                o[0] = q[3]; o[1] = q[9]; o[2] = q[6]; o[3] = q[0] * S; o[4] = q[5]; o[5] = q[11]; o[6] = q[8]; o[7] = q[2] * S; o[8] = q[4]; o[9] = q[10]; o[10] = q[7]; o[11] = q[1] * S;
                o[12] = d[13]; o[13] = d[14]; o[14] = d[15]; o[15] = 1; o[16] = d[16]; o[17] = d[17]; o[18] = d[18]; o[19] = d[19] + 256 * d[20];
            }
        }
        var box = new Aabb(new Vector3(cx * S - Near * S - 20, (float)b.H[5] * S - 120, cy * S - Near * S - 20), new Vector3(2 * Near * S + 40, 200, 2 * Near * S + 40));
        foreach (var u in used) { if (u.Kind == 0 && u.N > 0) RS.InstanceSetCustomAabb(u.Inst, box); if (u.N > 0) RS.MultimeshSetBuffer(u.Multi, u.Buf); if (u.N != u.Shown) { u.Shown = u.N; RS.MultimeshSetVisibleInstances(u.Multi, u.N); RS.InstanceSetVisible(u.Inst, u.N > 0); } }
    }
    const float Near = 1400;   // vehicles nearer than this cast shadows, in a box of their own: one box round all of them would spoil the shadow map's depth
    Batch New(Prim p, int kind)
    {
        if (!p.Mesh.IsValid) { p.Mesh = RS.MeshCreate(); RS.MeshAddSurfaceFromArrays(p.Mesh, RS.PrimitiveType.Triangles, p.Arrays); p.Arrays = null; }
        var b = new Batch { Kind = kind, Multi = RS.MultimeshCreate() }; RS.MultimeshSetMesh(b.Multi, p.Mesh); b.Inst = RS.InstanceCreate2(b.Multi, scenario); RS.InstanceGeometrySetMaterialOverride(b.Inst, (kind < 2 ? solid : clear).GetRid());
        RS.InstanceSetCustomAabb(b.Inst, new Aabb(new Vector3(-9000, -2000, -9000), new Vector3(18000, 8000, 18000))); if (kind > 0) RS.InstanceGeometrySetCastShadowsSetting(b.Inst, RS.ShadowCastingSetting.Off); used.Add(b); return b;
    }
    public void Clear()
    {
        foreach (var it in items.Values) Drop(it); items.Clear(); foreach (var u in used) { RS.FreeRid(u.Inst); RS.FreeRid(u.Multi); } used.Clear(); foreach (var p in prims) if (p != null && p.Mesh.IsValid) RS.FreeRid(p.Mesh);
    }
}
