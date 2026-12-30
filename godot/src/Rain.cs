using System;
using Godot;
using RS = Godot.RenderingServer;

namespace PortMeridian;

/// Rain and wet: what falls, the drops on the windscreen, and when the street mirrors what is on the screen.
public sealed class Rain
{
    const int Drops = 9000; readonly ShaderMaterial fall, glass; readonly Rid multi, inst; readonly QuadMesh quad = new() { Size = Vector2.One }; readonly MeshInstance3D pane; bool falls; Vector3 was; double wasAt, clock; Vector3 going;
    // ---- what is overhead: a small picture taken straight down, of how high the topmost thing is. Rain stops there. It is taken again when you
    // have gone 7 m, or twice a second, and only while it rains. Vehicles, trees and the lights are on a layer of their own and aren't in it.
    public const uint NoCover = 1 << 1, OnlyCover = 1 << 19; const int CoverPx = 256; const float CoverM = 60, CoverUp = 400; public bool Covers = true;
    SubViewport over; Camera3D eye; ShaderMaterial tell; Vector3 overAt; double overWhen = -9; bool covered;
    void Cover(bool on, Vector3 cam, Vector3 at, double now)
    {
        if (!on) { if (covered) { covered = false; overWhen = -9; RS.GlobalShaderParameterSet("pm_cover_at", Vector4.Zero); } return; }
        if (over == null)
        {
            over = new SubViewport { Size = new Vector2I(CoverPx, CoverPx), UseHdr2D = true, OwnWorld3D = false, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, PositionalShadowAtlasSize = 0, HandleInputLocally = false }; pane.GetParent().AddChild(over);
            eye = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = CoverM, Near = 1, Far = 1000, CullMask = 1 | OnlyCover, Current = true, Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, TonemapMode = Godot.Environment.ToneMapper.Linear } }; over.AddChild(eye);
            tell = World.Made("shader_type spatial;\nrender_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled;\nuniform sampler2D depth : hint_depth_texture, filter_nearest;\nuniform float base;\nvoid vertex() { POSITION = vec4(VERTEX.xy * 2.0, 1.0, 1.0); }\nvoid fragment() { float h = -1.0 - (1.0 - texture(depth, SCREEN_UV).r) * 999.0 + base; ALBEDO = vec3(clamp(h / 64.0, 0.0, 1.0)); ALPHA = 1.0; }\n");
            eye.AddChild(new MeshInstance3D { Mesh = quad, MaterialOverride = tell, Layers = OnlyCover, ExtraCullMargin = 16000, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new Vector3(0, 0, -5) }); RS.GlobalShaderParameterSet("pm_cover", over.GetTexture());
        }
        if (covered && now - overWhen < .5 && at.DistanceSquaredTo(overAt) < 49 && last.DistanceSquaredTo(cam - at) < .01f) return; overWhen = now; overAt = at; last = cam - at; covered = true;
        eye.GlobalTransform = new Transform3D(new Basis(Vector3.Right, Vector3.Forward, Vector3.Up), new Vector3(cam.X, cam.Y + CoverUp, cam.Z)); tell.SetShaderParameter("base", CoverUp + 32); over.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;   // (what is told: how high over cam.Y - 32, 64 m of it)
        RS.GlobalShaderParameterSet("pm_cover_at", new Vector4(cam.X - CoverM / 2, cam.Z - CoverM / 2, CoverM, cam.Y - 32));
    }
    Vector3 last;
    public void Streaks(int n) => RS.MultimeshSetVisibleInstances(multi, Math.Min(n, Drops));
    public bool Mirrors = true;   // F7: screen-space reflections, to see what they cost
    static ShaderMaterial Make(string file, string modes) => World.Made($"shader_type spatial;\nrender_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled{modes};\n#include \"res://shaders/{file}.gdshaderinc\"\n");
    public Rain(Node3D parent, Rid scenario)
    {
        fall = Make("rain", ", skip_vertex_transform, fog_disabled"); multi = RS.MultimeshCreate(); RS.MultimeshAllocateData(multi, Drops, RS.MultimeshTransformFormat.Transform3D); RS.MultimeshSetMesh(multi, quad.GetRid()); var b = new float[Drops * 12]; for (int i = 0; i < Drops; i++) b[i * 12] = b[i * 12 + 5] = b[i * 12 + 10] = 1; RS.MultimeshSetBuffer(multi, b);
        inst = RS.InstanceCreate2(multi, scenario); RS.InstanceGeometrySetMaterialOverride(inst, fall.GetRid()); RS.InstanceSetLayerMask(inst, NoCover); RS.InstanceGeometrySetCastShadowsSetting(inst, RS.ShadowCastingSetting.Off); RS.InstanceSetCustomAabb(inst, new Aabb(new Vector3(-20000, -5000, -20000), new Vector3(40000, 20000, 40000))); RS.InstanceSetVisible(inst, false);
        glass = Make("glass", ", depth_test_disabled, fog_disabled"); glass.RenderPriority = 100; pane = new MeshInstance3D { Mesh = quad, MaterialOverride = glass, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 16000 }; parent.AddChild(pane);
    }
    /// at: the camera in the world (m), so that a scene drawn round a new middle isn't taken for speed
    public void Show(Godot.Environment env, float wet, float rain, float windX, float windY, Vector3 cam, Vector3 at, float focal, float aspect, bool cab, float speed, Vector3 air, bool still, bool shore)
    {
        double now = GameThread.Now, dt = now - wasAt; if (dt > .002) { var v = (at - was) / (float)dt; going = dt > .5 || v.Length() > 150 || still ? Vector3.Zero : going.Lerp(v, .2f); was = at; wasAt = now; } clock = still ? 40 : now % 3600;
        RS.GlobalShaderParameterSet("pm_wet", new Vector4(wet, rain, (float)clock, 0)); bool on = rain > .02f; if (on != falls) { falls = on; RS.InstanceSetVisible(inst, on); } pane.Visible = on && cab;
        if (on) { fall.SetShaderParameter("cam", cam); fall.SetShaderParameter("wind", new Vector3(windX, 0, windY) * .1f); fall.SetShaderParameter("going", going); fall.SetShaderParameter("air", air); fall.SetShaderParameter("focal_px", focal); fall.SetShaderParameter("cab", cab ? 1 : 0); glass.SetShaderParameter("aspect", aspect); glass.SetShaderParameter("speed", speed); }
        Cover(on && Covers, cam, at, now); bool mirror = Mirrors && (wet > .04f || shore); if (env.SsrEnabled != mirror) { env.SsrEnabled = mirror; env.SsrMaxSteps = 72; env.SsrFadeIn = .12f; env.SsrFadeOut = 2; env.SsrDepthTolerance = .6f; }
    }
    public void Warm(bool on, Godot.Environment env, bool mirror, Vector3 cam, Vector3 at)
    {
        RS.InstanceSetVisible(inst, on || falls); if (!on) return; pane.Visible = true; if (Covers) { Cover(true, cam, at, GameThread.Now); over.RenderTargetUpdateMode = SubViewport.UpdateMode.Once; } env.SsrEnabled = mirror && Mirrors;
    }
    public void Clear() { RS.FreeRid(inst); RS.FreeRid(multi); }
}
