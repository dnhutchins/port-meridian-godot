using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RS = Godot.RenderingServer;

namespace PortMeridian;

/// Everything of the game's that Godot draws: the finished meshes, the trees and the vehicles' parts. Straight to the
/// rendering server: a thousand meshes that come and go need no nodes.
public sealed class World
{
    sealed class Item { public Rid Mesh, Inst, Mesh2, Inst2, Multi, Multi2; public int Kind, Tris, Count, Lift = -1; public double Ox, Oy; public bool HasOpaque, HasTrans, Near, Seen, Shown; public Vector4 Param = new(-9, 0, 0, 0); public List<(Rid Multi, Rid Inst, int Level)> Wood; public int Shows = -1; }
    sealed class Prim { public Godot.Collections.Array Arrays; public Rid Mesh; public Batch Solid, Far, Clear; }
    sealed class Batch { public Rid Multi, Inst; public float[] Buf = []; public int Kind, N, Cap, Shown = -1; }

    People people; public void Folk(Step a, Step b, float t) => people?.Show(a, b, t);
    readonly Rid scenario; readonly Dictionary<int, Item> items = []; readonly Dictionary<int, ModelData> models = []; readonly List<Prim> prims = [null];
    readonly ShaderMaterial[] mats = new ShaderMaterial[16]; ShaderMaterial solid, clear, far, lamp, loose, looseClear; readonly Rid[] shapes = new Rid[5]; readonly List<Material> keep = []; Trees trees; readonly List<Batch> used = [];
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
            code += $"#include \"res://shaders/{file}.gdshaderinc\"\n"; var m = Made(code); m.SetShaderParameter("tex", tex); m.SetShaderParameter("TONES", g.Tones); m.SetShaderParameter("MIXED", g.Mixed); keep.Add(m); return m;
        }
        // the ground's textures at 1024 (host/ground.mjs): colour, bumps, gloss and crevices of each
        Texture2DArray fine = null; { var l = new Godot.Collections.Array<Image>(); foreach (var n in new[] { "asphalt", "concrete", "slabs", "tiles", "grass", "gravel" }) foreach (var p in new[] { "color", "bump", "gloss" }) { var im = new Image(); if (im.LoadWebpFromBuffer(System.IO.File.ReadAllBytes(System.IO.Path.Combine(g.Data, "ground", $"{n}-{p}.webp"))) != Error.Ok) throw new Exception("no texture " + n); im.Convert(Image.Format.Rgb8); im.GenerateMipmaps(); l.Add(im); } fine = new Texture2DArray(); fine.CreateFromImages(l); foreach (var im in l) im.Dispose(); }
        for (int i = 0; i < 16; i++)
        {   // ground, buildings, props, rooms · far or near · solid or see-through
            bool near = (i & 2) != 0, trans = (i & 1) != 0;
            var m = mats[i] = Make("world", trans ? ", depth_draw_never" : "", near ? "NEARD" : "", trans ? "TRANS" : "");
            m.SetShaderParameter("kind", i / 4); m.SetShaderParameter("mat_tex", mat); m.SetShaderParameter("reach_r", new Vector3(g.View, g.DeepR, g.NearR)); m.SetShaderParameter("grass", g.GrassLayer);
            m.SetShaderParameter("fac_l", g.FacadeL); m.SetShaderParameter("fac_p", g.FacadeP); m.SetShaderParameter("fac_n", g.FacadeN); m.SetShaderParameter("grain_l", g.GrainL); m.SetShaderParameter("gnd_l", g.GroundL); m.SetShaderParameter("gnd_d", g.GroundD); if (fine != null) m.SetShaderParameter("fine_tex", fine);
        }
        far = Make("world", ", skip_vertex_transform", "FAR"); far.SetShaderParameter("mat_tex", mat); far.SetShaderParameter("grass", -1f); far.SetShaderParameter("reach_r", new Vector3(g.View, g.DeepR, g.NearR)); far.SetShaderParameter("origin", Vector2I.Zero);
        lamp = Make("lamp", ", unshaded, skip_vertex_transform"); loose = Make("loose", ", unshaded, skip_vertex_transform"); looseClear = Make("loose", ", unshaded, skip_vertex_transform, depth_draw_never", "TRANS"); g.Shapes[4] = MeshData.Square();
        for (int i = 0; i < 5; i++) { shapes[i] = RS.MeshCreate(); RS.MeshAddSurfaceFromArrays(shapes[i], RS.PrimitiveType.Triangles, g.Shapes[i], null, null, (RS.ArrayFormat)(i < 4 ? MeshData.ShapeFormat : 0)); RS.MeshSurfaceSetMaterial(shapes[i], 0, (i < 4 ? far : lamp).GetRid()); }
        people = new People(scenario); solid = Make("model", ""); clear = Make("model", "", "TRANS"); trees = new Trees(g.View); foreach (var m in mats) m.SetShaderParameter("leaf_tex", trees.Sprays);
    }
    static readonly List<(ShaderMaterial, string)> made = [];
    /// A material from its code; remembered, so that Reload can read it again.
    /// The same text is the same shader: each costs memory, some 50 MB with the driver, and time at the start.
    static readonly Dictionary<string, Shader> shaders = [];
    public static ShaderMaterial Made(string code) { if (!shaders.TryGetValue(code, out var s)) shaders[code] = s = new Shader { Code = code }; var m = new ShaderMaterial { Shader = s }; made.Add((m, code)); return m; }
    /// The shaders again, from a folder instead of the package (Main.Compare's --watch, for tuning them).
    public void Reload(string dir)
    {
        string In(string code) => System.Text.RegularExpressions.Regex.Replace(code, "#include \"res://shaders/([^\"]+)\"", m => In(System.IO.File.ReadAllText(System.IO.Path.Combine(dir, m.Groups[1].Value))));
        foreach (var (m, code) in made) m.Shader.Code = In(code);
    }
    public bool Ready => solid != null;

    // ---- meshes, in the order the game made and freed them
    public int Take(GameThread g, double ms)
    {
        double until = GameThread.Now + ms / 1000; int done = 0;
        while (g.Ops.TryPeek(out var o) && (o.Work == null || o.Work.IsCompleted)) { g.Ops.TryDequeue(out _); Do(o); Applied++; done++; if (GameThread.Now > until) break; }
        return done;
    }
    static int Mats(int kind) => (kind == 3 ? 0 : kind == 4 ? 3 : Math.Min(kind, 2)) * 4;   // which materials: a layer has the ground's
    bool inside;
    /// In a room: the trees, which are always there, go; and the shader is told where you are, to cut away what would hide you (m, in the scene).
    public void Room(bool on, float x, float z) { if (on != inside) { inside = on; foreach (var it in items.Values) if (it.Wood != null) it.Shows = -1; } if (on) for (int i = 12; i < 16; i++) mats[i].SetShaderParameter("you", new Vector2(x, z)); }
    void Do(Op o)
    {
        switch (o.Kind)
        {
            case -1: if (items.Remove(o.Id, out var gone)) Drop(gone); return;
            case 100: models[o.Id] = o.Work.Result.Model; return;
            case 102: people.Add(o.Id, o.Work.Result.Opaque); return;
            case 101: while (prims.Count <= o.Id) prims.Add(null); prims[o.Id] = new Prim { Arrays = MeshData.Model(models[o.Model], o.First, o.Count) }; return;
        }
        var b = o.Work.Result; var it = new Item { Kind = o.Kind, Ox = o.Ox, Oy = o.Oy, Tris = b.Triangles };
        if (o.Kind == 9)
        {
            it.Wood = [];
            for (int k = 0; k < Trees.Kinds; k++)
            {   // each kind three times, once for each level of detail; which of them are switched on is told by how far off the tile is (Look)
                int from = b.TreeCounts[k], n = b.TreeCounts[k + 1] - from; if (n == 0) continue; var rows = b.Trees.AsSpan(from * 16, n * 16).ToArray();
                for (int l = 0; l < 3; l++) { var mm = RS.MultimeshCreate(); RS.MultimeshAllocateData(mm, n, RS.MultimeshTransformFormat.Transform3D, true); RS.MultimeshSetMesh(mm, (l == 0 ? trees.Near : l == 1 ? trees.Mid : trees.Far)[k].GetRid()); RS.MultimeshSetBuffer(mm, rows); var i = RS.InstanceCreate2(mm, scenario); RS.InstanceSetLayerMask(i, Rain.NoCover); RS.InstanceSetVisible(i, false); it.Wood.Add((mm, i, l)); }
            }
            it.Shown = true;
        }
        else if (o.Kind is 10 or 11)
        {
            it.Multi = RS.MultimeshCreate(); RS.MultimeshAllocateData(it.Multi, o.Count, RS.MultimeshTransformFormat.Transform3D, true, true); RS.MultimeshSetMesh(it.Multi, shapes[o.Shape]); RS.MultimeshSetBuffer(it.Multi, b.Rows);
            it.Inst = RS.InstanceCreate2(it.Multi, scenario); RS.InstanceSetCustomAabb(it.Inst, b.Box); RS.InstanceGeometrySetCastShadowsSetting(it.Inst, RS.ShadowCastingSetting.Off); RS.InstanceSetVisible(it.Inst, false); it.HasOpaque = true; Triangles += it.Tris;
        }
        else
        {
            Triangles += it.Tris; int m = Mats(o.Kind);
            (Rid, Rid) Part(Godot.Collections.Array a, int mat) { var me = RS.MeshCreate(); RS.MeshAddSurfaceFromArrays(me, RS.PrimitiveType.Triangles, a, null, null, (RS.ArrayFormat)MeshData.Format); a.Dispose();   /* let go now: C# clears up too seldom to wait for */ RS.MeshSurfaceSetMaterial(me, 0, mats[mat].GetRid()); var i = RS.InstanceCreate2(me, scenario); RS.InstanceSetVisible(i, false); return (me, i); }
            if (b.Opaque != null || b.Lifted != null)
            {   // what is drawn nearer than it is, is a surface of its own (it.Lift), with a shader of its own close by
                (it.Mesh, it.Inst) = Part(b.Opaque ?? b.Lifted, m); it.HasOpaque = true; if (b.Lifted != null) it.Lift = 0;
                if (b.Opaque != null && b.Lifted != null) { it.Lift = 1; RS.MeshAddSurfaceFromArrays(it.Mesh, RS.PrimitiveType.Triangles, b.Lifted, null, null, (RS.ArrayFormat)MeshData.Format); b.Lifted.Dispose(); RS.MeshSurfaceSetMaterial(it.Mesh, 1, mats[m].GetRid()); }
                RS.InstanceGeometrySetFlag(it.Inst, RS.InstanceFlags.UseBakedLight, true); if (o.Kind == 0) RS.InstanceGeometrySetCastShadowsSetting(it.Inst, RS.ShadowCastingSetting.Off); }
            if (b.Trans != null) { (it.Mesh2, it.Inst2) = Part(b.Trans, m + 1); it.HasTrans = true; RS.InstanceGeometrySetCastShadowsSetting(it.Inst2, RS.ShadowCastingSetting.Off); }
        }
        items[o.Id] = it; Place(it);
    }
    void Drop(Item it) { if (it.Wood != null) foreach (var (m, i, _) in it.Wood) { RS.FreeRid(i); RS.FreeRid(m); } if (it.Kind != 9) Triangles -= it.Tris; foreach (var r in new[] { it.Inst, it.Inst2, it.Mesh, it.Mesh2, it.Multi, it.Multi2 }) if (r.IsValid) RS.FreeRid(r); }
    void Place(Item it) { var t = new Transform3D(Basis.Identity, new Vector3((float)((it.Ox - ox) * MeshData.S), 0, (float)((it.Oy - oy) * MeshData.S))); if (it.Wood != null) foreach (var (_, i, _) in it.Wood) RS.InstanceSetTransform(i, t); if (it.HasOpaque) RS.InstanceSetTransform(it.Inst, t); if (it.HasTrans) RS.InstanceSetTransform(it.Inst2, t); }

    /// The scene is drawn round an origin that comes along (the game works out where, in doubles).
    public bool Origin(double x, double y) { if (x == ox && y == oy) return false; ox = x; oy = y; foreach (var it in items.Values) Place(it); foreach (var m in mats) m.SetShaderParameter("origin", new Vector2I((int)Math.Round(x / 10000), (int)Math.Round(y / 10000))); return true; }

    public void Show(Step s)
    {
        foreach (var it in items.Values) it.Seen = false;
        for (int i = 0; i < s.Nm; i += GameThread.MeshFloats)
        {
            if (!items.TryGetValue((int)s.Meshes[i], out var it) || it.Kind == 9) continue; it.Seen = true;
            if (it.Kind >= 10)
            {   // the biggest `Count` of them are worth seeing from here
                int n = (int)s.Meshes[i + 1]; if (n != it.Count) { it.Count = n; RS.MultimeshSetVisibleInstances(it.Multi, n); }
                var f = new Vector4(s.Meshes[i + 2], s.Meshes[i + 3], MathF.Round(s.Meshes[i + 4] * 32) / 32, 0); if (f != it.Param) { it.Param = f; RS.InstanceGeometrySetShaderParameter(it.Inst, Inst, f); } continue;
            }
            bool near = s.Meshes[i + 1] > .5f; var p = new Vector4(s.Meshes[i + 2], s.Meshes[i + 3], MathF.Round(s.Meshes[i + 4] * 32) / 32, 0);
            if (near != it.Near) { it.Near = near; int m = Mats(it.Kind) + (near ? 2 : 0); if (it.Lift >= 0) RS.InstanceSetSurfaceOverrideMaterial(it.Inst, it.Lift, mats[m].GetRid()); if (it.HasTrans) RS.InstanceSetSurfaceOverrideMaterial(it.Inst2, 0, mats[m + 1].GetRid()); }
            if (p != it.Param) { it.Param = p; if (it.HasOpaque) RS.InstanceGeometrySetShaderParameter(it.Inst, Inst, p); if (it.HasTrans) RS.InstanceGeometrySetShaderParameter(it.Inst2, Inst, p); }
        }
        foreach (var it in items.Values) if (it.Kind != 9 && it.Seen != it.Shown) { it.Shown = it.Seen; if (it.HasOpaque) RS.InstanceSetVisible(it.Inst, it.Seen); if (it.HasTrans) RS.InstanceSetVisible(it.Inst2, it.Seen); }
    }
    /// The triangles that are new every step: a row each, as the game wrote it (renderer.js), in buffers that are kept: a mesh
    /// made anew every step has the renderer wait for the graphics card every time.
    Step looseOf; readonly Rid[] looseMulti = new Rid[2], looseInst = new Rid[2]; readonly int[] looseCap = new int[2], looseShown = new int[2]; Rid triangle; readonly float[][] looseBufs = [[], []];
    public void Loose(Step s)
    {
        if (s == looseOf) return; looseOf = s; const int L = GameThread.LooseFloats;
        for (int k = 0; k < 2; k++)
        {
            var (v, nf) = k == 0 ? (s.Solid, s.Ns) : (s.Clear, s.Nc); int n = nf / L; if (n == 0 && looseShown[k] == 0) continue;
            if (!looseMulti[k].IsValid)
            {
                if (!triangle.IsValid) { triangle = RS.MeshCreate(); var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = new Vector3[] { new(0, 0, 0), new(1, 0, 0), new(2, 1, 0) }; RS.MeshAddSurfaceFromArrays(triangle, RS.PrimitiveType.Triangles, a); }
                looseMulti[k] = RS.MultimeshCreate(); RS.MultimeshSetMesh(looseMulti[k], triangle); looseInst[k] = RS.InstanceCreate2(looseMulti[k], scenario); RS.InstanceSetLayerMask(looseInst[k], Rain.NoCover); RS.InstanceGeometrySetMaterialOverride(looseInst[k], (k == 0 ? loose : looseClear).GetRid());
                RS.InstanceGeometrySetCastShadowsSetting(looseInst[k], RS.ShadowCastingSetting.Off); RS.InstanceSetCustomAabb(looseInst[k], new Aabb(new Vector3(-9000, -2000, -9000), new Vector3(18000, 8000, 18000)));
            }
            if (n > looseCap[k]) { while (looseCap[k] < n) looseCap[k] = Math.Max(256, looseCap[k] * 2); RS.MultimeshAllocateData(looseMulti[k], looseCap[k], RS.MultimeshTransformFormat.Transform3D, true, true); }
            if (n > 0) { ref var looseBuf = ref looseBufs[k]; if (looseBuf.Length != looseCap[k] * L) looseBuf = new float[looseCap[k] * L]; Array.Copy(v, looseBuf, nf); RS.MultimeshSetBuffer(looseMulti[k], looseBuf); }
            if (n != looseShown[k]) { looseShown[k] = n; RS.MultimeshSetVisibleInstances(looseMulti[k], n); RS.InstanceSetVisible(looseInst[k], n > 0); }
        }
    }
    /// Each tile of trees (160 m square) with the levels of detail that any of its trees is at.
    public void TreeReach(float k) => trees?.Reach(k);
    void Woods(Vector3 cam)
    {
        trees.Look(cam); const float T = 160;
        foreach (var it in items.Values)
        {
            if (it.Wood == null) continue; float x = (float)((it.Ox - ox) * MeshData.S), z = (float)((it.Oy - oy) * MeshData.S), dx = Math.Max(Math.Max(x - cam.X, 0), cam.X - x - T), dz = Math.Max(Math.Max(z - cam.Z, 0), cam.Z - z - T), near = MathF.Sqrt(dx * dx + dz * dz), fx = Math.Max(Math.Abs(x - cam.X), Math.Abs(x + T - cam.X)), fz = Math.Max(Math.Abs(z - cam.Z), Math.Abs(z + T - cam.Z)), far = MathF.Sqrt(fx * fx + fz * fz);
            int shows = inside ? 0 : (near < trees.NearTo ? 1 : 0) | (near < trees.MidTo && far > .8f * trees.NearTo ? 2 : 0) | (near < trees.FarTo && far > .8f * trees.MidTo ? 4 : 0); if (shows == it.Shows) continue; it.Shows = shows; foreach (var (_, i, l) in it.Wood) RS.InstanceSetVisible(i, (shows >> l & 1) != 0);
        }
    }
    /// While the game loads (Main.Warm): a tree of each kind at each level of detail, and a far town's shapes, so that their shaders are made then.
    readonly List<(Rid, Rid)> warm = []; readonly List<Rid> warmRooms = []; Rid warmRoom; Godot.Collections.Array roomy;
    public void Warm(bool on, Vector3 at)
    {
        if (!on) { foreach (var (m, i) in warm) { RS.FreeRid(i); RS.FreeRid(m); } warm.Clear(); people.Warm(null); foreach (var i in warmRooms) RS.FreeRid(i); warmRooms.Clear(); if (warmRoom.IsValid) RS.FreeRid(warmRoom); warmRoom = default; return; } if (warm.Count > 0) return;
        void One(Rid mesh, bool custom)
        {
            var mm = RS.MultimeshCreate(); RS.MultimeshAllocateData(mm, 1, RS.MultimeshTransformFormat.Transform3D, true, custom); RS.MultimeshSetMesh(mm, mesh); var row = new float[custom ? 20 : 16]; row[0] = row[5] = row[10] = .3f; row[3] = at.X; row[7] = at.Y; row[11] = at.Z; RS.MultimeshSetBuffer(mm, row);
            var i = RS.InstanceCreate2(mm, scenario); RS.InstanceSetLayerMask(i, Rain.NoCover); RS.InstanceSetCustomAabb(i, new Aabb(at - Vector3.One * 9, Vector3.One * 18)); if (custom) RS.InstanceGeometrySetCastShadowsSetting(i, RS.ShadowCastingSetting.Off); warm.Add((mm, i));
        }
        foreach (var l in new[] { trees.Near, trees.Mid, trees.Far }) foreach (var m in l) One(m.GetRid(), false); foreach (var s in shapes) One(s, true); people.Warm(at);
        roomy ??= MeshData.Point(); warmRoom = RS.MeshCreate(); RS.MeshAddSurfaceFromArrays(warmRoom, RS.PrimitiveType.Triangles, roomy, null, null, (RS.ArrayFormat)MeshData.Format);
        foreach (int m in new[] { 12, 14, 15 }) { var i = RS.InstanceCreate2(warmRoom, scenario); RS.InstanceGeometrySetMaterialOverride(i, mats[m].GetRid()); RS.InstanceGeometrySetFlag(i, RS.InstanceFlags.UseBakedLight, true); RS.InstanceSetTransform(i, new Transform3D(Basis.Identity, at)); RS.InstanceSetCustomAabb(i, new Aabb(-Vector3.One, Vector3.One * 2)); warmRooms.Add(i); }
    }
    readonly Vector4[] hidden = new Vector4[32]; int hiddenN; double hiddenSum;
    /// The props that are down: their standing copies are left out of the props' meshes.
    public void Hide(double[] h, long ox, long oy)
    {
        int n = (int)h[109]; double sum = n + ox * 3.0 + oy * 7.0; for (int i = 0; i < n * 2; i++) sum = sum * 1.0001 + h[110 + i] * (i + 1); if (sum == hiddenSum) return; hiddenSum = sum; hiddenN = n;
        for (int i = 0; i < n; i++) { float x = (float)((h[110 + i * 2] - ox) * .1), y = (float)((h[111 + i * 2] - oy) * .1); ref var v = ref hidden[i >> 1]; if ((i & 1) == 0) v = new Vector4(x, y, 1e9f, 1e9f); else { v.Z = x; v.W = y; } }
        for (int m = 8; m < 12; m++) { mats[m].SetShaderParameter("hide_props", hidden); mats[m].SetShaderParameter("hide_n", n); }
    }
    public void Look(Vector3 cam, float night, Vector2 hide, float focal, float reach, Vector3 light) { Woods(cam); foreach (var m in new[] { far, lamp }) { m.SetShaderParameter("cam", cam); m.SetShaderParameter("night_e", night); m.SetShaderParameter("focal_px", focal); m.SetShaderParameter("far_reach", reach); } loose.SetShaderParameter("light", light); looseClear.SetShaderParameter("light", light); foreach (var m in mats) { m.SetShaderParameter("cam", cam); m.SetShaderParameter("night_e", night); m.SetShaderParameter("hide_at", hide); } }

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
    public static int NewParts;
    Batch New(Prim p, int kind)
    {
        NewParts++;
        if (!p.Mesh.IsValid) { p.Mesh = RS.MeshCreate(); RS.MeshAddSurfaceFromArrays(p.Mesh, RS.PrimitiveType.Triangles, p.Arrays); p.Arrays = null; }
        var b = new Batch { Kind = kind, Multi = RS.MultimeshCreate() }; RS.MultimeshSetMesh(b.Multi, p.Mesh); b.Inst = RS.InstanceCreate2(b.Multi, scenario); RS.InstanceSetLayerMask(b.Inst, Rain.NoCover); RS.InstanceGeometrySetMaterialOverride(b.Inst, (kind < 2 ? solid : clear).GetRid());
        RS.InstanceSetCustomAabb(b.Inst, new Aabb(new Vector3(-9000, -2000, -9000), new Vector3(18000, 8000, 18000))); if (kind > 0) RS.InstanceGeometrySetCastShadowsSetting(b.Inst, RS.ShadowCastingSetting.Off); used.Add(b); return b;
    }
    public void Clear()
    {
        people?.Clear();
        foreach (var it in items.Values) Drop(it); items.Clear(); foreach (var r in looseInst.Concat(looseMulti).Append(triangle).Concat(shapes)) if (r.IsValid) RS.FreeRid(r); foreach (var u in used) { RS.FreeRid(u.Inst); RS.FreeRid(u.Multi); } used.Clear(); foreach (var p in prims) if (p != null && p.Mesh.IsValid) RS.FreeRid(p.Mesh);
    }
}
