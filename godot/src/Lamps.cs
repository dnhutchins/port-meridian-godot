using System;
using System.Collections.Generic;
using Godot;
using RS = Godot.RenderingServer;

namespace PortMeridian;

/// The lights that stand still, out to 760 m (the grid a little further, for what has been driven since it was made): a table and a grid over the ground that every surface looks into (light.gdshaderinc),
/// the glow at their heads, and Godot's own lights with shadows for the few nearest street lamps.
public sealed class Lamps
{
    public const int Floats = 14, Most = 4096; const int N = 112, Cell = 16, Near = 6;   // as frame.js, __statics, writes them
    readonly Image table = Image.CreateEmpty(1024, Most / 256, false, Image.Format.Rgbaf), grid = Image.CreateEmpty(N, N * 2, false, Image.Format.Rgbaf); readonly ImageTexture tableTex, gridTex;
    readonly float[] cells = new float[N * N * 8], best = new float[N * N * 8], rows = new float[Most * 16]; readonly byte[] cellBytes = new byte[N * N * 32], rowBytes = new byte[Most * 64];
    readonly SpotLight3D[] real = new SpotLight3D[Near]; readonly ShaderMaterial halo, beam, streak; Rid haloMulti, haloInst, beamMulti, beamInst, streakMulti, streakInst; readonly Rid scenario; readonly QuadMesh quad; readonly CylinderMesh cone;
    readonly float[] glow = new float[Most * 20]; float[] list = []; public int Count; double ox, oy, gx, gy; float beamOn = -1, wetOn = -1; (float d, int i)[] order = [];

    public Lamps(Node3D parent, Rid scenario)
    {
        this.scenario = scenario; tableTex = ImageTexture.CreateFromImage(table); gridTex = ImageTexture.CreateFromImage(grid); RS.GlobalShaderParameterSet("pm_lamps", tableTex); RS.GlobalShaderParameterSet("pm_lamp_grid", gridTex); wallTex = ImageTexture.CreateFromImage(walls); RS.GlobalShaderParameterSet("pm_lamp_walls", wallTex);
        for (int i = 0; i < Near; i++) { var l = real[i] = new SpotLight3D { Visible = false, Layers = Rain.NoCover, ShadowEnabled = true, ShadowBias = .04f, ShadowNormalBias = 1.5f, SpotAttenuation = 1.1f, SpotAngleAttenuation = .8f, LightSpecular = .5f, LightSize = .15f }; parent.AddChild(l); }
        ShaderMaterial Make(string d, string file = "halo", string more = "") => World.Made($"shader_type spatial;\nrender_mode unshaded, blend_add, depth_draw_never, cull_disabled, skip_vertex_transform, fog_disabled, shadows_disabled{more};\n{d}#include \"res://shaders/{file}.gdshaderinc\"\n");
        halo = Make(""); beam = Make("#define BEAM\n"); quad = new QuadMesh { Size = Vector2.One }; cone = new CylinderMesh { TopRadius = .03f, BottomRadius = 1, Height = 1, RadialSegments = 20, Rings = 4, CapTop = false, CapBottom = false };
        (haloMulti, haloInst) = Rows(quad.GetRid(), halo); var turned = Lowered(cone); (beamMulti, beamInst) = Rows(turned.GetRid(), beam); keep = turned; streak = Make("", "streak", ", depth_test_disabled"); (streakMulti, streakInst) = Rows(quad.GetRid(), streak);
    }
    readonly Image walls = Image.CreateEmpty(64, Most, false, Image.Format.R8); readonly ImageTexture wallTex; readonly byte[] wallBytes = new byte[Most * 64];   // how far off the walls round each street lamp are (frame.js, __walls)
    public int Shadows = Near;   // how many of the nearest are Godot's own, with shadows
    readonly Mesh keep;
    static ArrayMesh Lowered(CylinderMesh c)
    {   // its tip at the lamp, one metre down
        var a = c.GetMeshArrays(); var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); for (int i = 0; i < v.Length; i++) v[i].Y -= .5f; a[(int)Mesh.ArrayType.Vertex] = v; var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return m;
    }
    (Rid, Rid) Rows(Rid mesh, ShaderMaterial m)
    {
        var mm = RS.MultimeshCreate(); RS.MultimeshAllocateData(mm, Most, RS.MultimeshTransformFormat.Transform3D, true, true); RS.MultimeshSetMesh(mm, mesh); RS.MultimeshSetVisibleInstances(mm, 0); var i = RS.InstanceCreate2(mm, scenario); RS.InstanceGeometrySetMaterialOverride(i, m.GetRid()); RS.InstanceSetLayerMask(i, Rain.NoCover);
        RS.InstanceGeometrySetCastShadowsSetting(i, RS.ShadowCastingSetting.Off); RS.InstanceSetCustomAabb(i, new Aabb(new Vector3(-1200, -1000, -1200), new Vector3(2400, 4000, 2400))); return (mm, i);
    }

    /// A new list from the game (its own units, round ox, oy): what is in each square, and the glow's rows.
    public void Take(double lx, double ly, float[] a, int n, byte[] round)
    {
        Array.Clear(wallBytes); Buffer.BlockCopy(round, 0, wallBytes, 0, Math.Min(round.Length, wallBytes.Length)); walls.SetData(64, Most, false, Image.Format.R8, wallBytes); wallTex.Update(walls);   // (the street lamps come first in the list)
        ox = lx; oy = ly; Count = n = Math.Min(n, Most); list = a; order = new (float, int)[n]; gx = ox - N * Cell * 5; gy = oy - N * Cell * 5;   // (10 game units a metre)
        Array.Clear(cells); Array.Fill(best, float.MaxValue); Array.Clear(glow); int g = 0; float half = N * Cell / 2f;
        for (int i = 0; i < n; i++)
        {
            var q = a.AsSpan(i * Floats, Floats); float x = q[0] * .1f + half, y = q[1] * .1f + half, h = q[2] * .1f, reach = q[3] * .1f; int o = i * 16; float cos = q[11] > -1.5f ? MathF.Cos(MathF.Acos(Math.Clamp(q[11], -.05f, 1)) * 1.05f) : -2;
            rows[o] = x; rows[o + 1] = h; rows[o + 2] = y; rows[o + 3] = reach; rows[o + 7] = q[7] * .1f; var dir = new Vector3(q[8], q[10], q[9]).Normalized(); rows[o + 8] = dir.X; rows[o + 9] = dir.Y; rows[o + 10] = dir.Z; rows[o + 11] = cos; float kind = q[13], strong = Math.Max(1e-3f, Math.Max(q[4], Math.Max(q[5], q[6]))); rows[o + 12] = q[12] * .1f; rows[o + 13] = kind;
            var lin = new Color(q[4] / strong, q[5] / strong, q[6] / strong).SrgbToLinear(); rows[o + 4] = lin.R * strong * 7; rows[o + 5] = lin.G * strong * 7; rows[o + 6] = lin.B * strong * 7;
            int x0 = Math.Max(0, (int)MathF.Floor((x - reach) / Cell)), x1 = Math.Min(N - 1, (int)MathF.Floor((x + reach) / Cell)), y0 = Math.Max(0, (int)MathF.Floor((y - reach) / Cell)), y1 = Math.Min(N - 1, (int)MathF.Floor((y + reach) / Cell));
            for (int cy = y0; cy <= y1; cy++) for (int cx = x0; cx <= x1; cx++)
                {
                    float dx = Math.Max(Math.Max(cx * Cell - x, 0), x - (cx + 1) * Cell), dy = Math.Max(Math.Max(cy * Cell - y, 0), y - (cy + 1) * Cell); if (dx * dx + dy * dy >= reach * reach) continue;
                    float mx = (cx + .5f) * Cell - x, my = (cy + .5f) * Cell - y, k = MathF.Sqrt(mx * mx + my * my) / reach + 3 / (strong + 1); int c = (cy * N * 2) * 4 + cx * 4, b = (cy * N + cx) * 8, p = 8; while (p > 0 && k < best[b + p - 1]) p--; if (p == 8) continue;
                    int At(int s) => c + (s < 4 ? s : N * 4 + s - 4); for (int m = 7; m > p; m--) { best[b + m] = best[b + m - 1]; cells[At(m)] = cells[At(m - 1)]; } best[b + p] = k; cells[At(p)] = i + 1;
                }
            if (kind > 1.5f) continue; int e = g++ * 20; glow[e] = glow[e + 5] = glow[e + 10] = 1; glow[e + 3] = x - half; glow[e + 7] = h; glow[e + 11] = y - half; glow[e + 12] = lin.R * strong / 8; glow[e + 13] = lin.G * strong / 8; glow[e + 14] = lin.B * strong / 8; glow[e + 15] = 1; glow[e + 16] = q[7] * .1f; glow[e + 17] = dir.X; glow[e + 18] = dir.Z; glow[e + 19] = kind > .5f ? q[12] * .1f + 1.2f : q[12] * .1f + 3.6f;
        }
        Buffer.BlockCopy(rows, 0, rowBytes, 0, rowBytes.Length); Buffer.BlockCopy(cells, 0, cellBytes, 0, cellBytes.Length);
        table.SetData(1024, Most / 256, false, Image.Format.Rgbaf, rowBytes); tableTex.Update(table); grid.SetData(N, N * 2, false, Image.Format.Rgbaf, cellBytes); gridTex.Update(grid);
        foreach (var m in new[] { haloMulti, beamMulti, streakMulti }) { RS.MultimeshSetBuffer(m, glow); RS.MultimeshSetVisibleInstances(m, g); } glows = g;
    }
    int glows;
    /// While the game loads (Main.Warm): one of everything is drawn, by day as well, so that its shaders are made then.
    public void Warm(bool on, Vector3 at)
    {
        foreach (var m in new[] { haloMulti, beamMulti, streakMulti }) RS.MultimeshSetVisibleInstances(m, on ? Math.Max(1, glows) : glows); RS.InstanceSetVisible(beamInst, on || beamOn > 0); RS.InstanceSetVisible(streakInst, on || wetOn > 0);
        if (on && Shadows > 0) { var l = real[0]; l.Position = at + Vector3.Up * 6; l.Basis = Basis.LookingAt(Vector3.Down, Vector3.Right); l.SpotRange = 20; l.SpotAngle = 60; l.LightEnergy = .01f; l.Visible = true; }
    }
    /// Each frame: where the list stands in the scene, how bright the lamps burn, and which of them are Godot's own.
    public void Show(double sx, double sy, float burn, float air, float wet, Vector3 cam, Vector3 ahead, float focal)
    {
        if (Count == 0) burn = 0; var at = new Vector4((float)((gx - sx) * .1), (float)((gy - sy) * .1), burn, Cell); RS.GlobalShaderParameterSet("pm_lamp_at", at); var t = new Transform3D(Basis.Identity, new Vector3((float)((ox - sx) * .1), 0, (float)((oy - sy) * .1))); RS.InstanceSetTransform(haloInst, t); RS.InstanceSetTransform(beamInst, t); RS.InstanceSetTransform(streakInst, t);
        foreach (var m in new[] { halo, beam, streak }) { m.SetShaderParameter("cam", cam); m.SetShaderParameter("air", air); m.SetShaderParameter("focal_px", focal); } bool b = burn > .001f && air > .01f; if (b != beamOn > 0) { beamOn = b ? 1 : 0; RS.InstanceSetVisible(beamInst, b); } b = burn > .001f && wet > .03f; if (b != wetOn > 0) { wetOn = b ? 1 : 0; RS.InstanceSetVisible(streakInst, b); }
        var mid = cam + ahead * 8; int n = 0; if (burn > .001f) for (int i = 0; i < Count; i++) { int o = i * 16; if (rows[o + 13] > .5f) continue; float dx = rows[o] + at.X - mid.X, dy = rows[o + 1] - mid.Y, dz = rows[o + 2] + at.Y - mid.Z, d = dx * dx + dy * dy + dz * dz; if (d < 90 * 90) order[n++] = (d, i); }
        Array.Sort(order, 0, n); int own = Shadows; float far = own == 0 ? 0 : n > own ? MathF.Sqrt(order[own].d) : 90; RS.GlobalShaderParameterSet("pm_near", new Vector4(mid.X, mid.Y, mid.Z, far));
        for (int k = 0; k < Near; k++)
        {
            var l = real[k]; float w = k < Math.Min(n, own) ? 1 - Mathf.SmoothStep(.75f * far, far, MathF.Sqrt(order[k].d)) : 0; if (w < .002f) { l.Visible = false; continue; } int o = order[k].i * 16; float r = rows[o + 4], g = rows[o + 5], bl = rows[o + 6], most = Math.Max(r, Math.Max(g, bl));
            l.Position = new Vector3(rows[o] + at.X, rows[o + 1], rows[o + 2] + at.Y); var dir = new Vector3(rows[o + 8], rows[o + 9], rows[o + 10]); l.Basis = Basis.LookingAt(dir, MathF.Abs(dir.Y) > .98f ? Vector3.Right : Vector3.Up); l.SpotRange = rows[o + 3]; l.SpotAngle = Mathf.RadToDeg(MathF.Acos(rows[o + 11])); l.LightColor = new Color(r / most, g / most, bl / most).LinearToSrgb(); l.LightEnergy = most * burn * w; l.Visible = true;
        }
    }
    public void Clear() { foreach (var r in new[] { haloInst, beamInst, streakInst, haloMulti, beamMulti, streakMulti }) RS.FreeRid(r); }
}
