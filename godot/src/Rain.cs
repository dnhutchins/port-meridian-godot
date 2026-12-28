using System;
using Godot;
using RS = Godot.RenderingServer;

namespace PortMeridian;

/// Rain and wet: what falls, the drops on the windscreen, and when the street mirrors what is on the screen.
public sealed class Rain
{
    const int Drops = 9000; readonly ShaderMaterial fall, glass; readonly Rid multi, inst; readonly QuadMesh quad = new() { Size = Vector2.One }; readonly MeshInstance3D pane; bool falls; Vector3 was; double wasAt, clock; Vector3 going;
    public void Streaks(int n) => RS.MultimeshSetVisibleInstances(multi, Math.Min(n, Drops));
    public bool Mirrors = true;   // F7: screen-space reflections, to see what they cost
    static ShaderMaterial Make(string file, string modes) => World.Made($"shader_type spatial;\nrender_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled{modes};\n#include \"res://shaders/{file}.gdshaderinc\"\n");
    public Rain(Node3D parent, Rid scenario)
    {
        fall = Make("rain", ", skip_vertex_transform, fog_disabled"); multi = RS.MultimeshCreate(); RS.MultimeshAllocateData(multi, Drops, RS.MultimeshTransformFormat.Transform3D); RS.MultimeshSetMesh(multi, quad.GetRid()); var b = new float[Drops * 12]; for (int i = 0; i < Drops; i++) b[i * 12] = b[i * 12 + 5] = b[i * 12 + 10] = 1; RS.MultimeshSetBuffer(multi, b);
        inst = RS.InstanceCreate2(multi, scenario); RS.InstanceGeometrySetMaterialOverride(inst, fall.GetRid()); RS.InstanceGeometrySetCastShadowsSetting(inst, RS.ShadowCastingSetting.Off); RS.InstanceSetCustomAabb(inst, new Aabb(new Vector3(-20000, -5000, -20000), new Vector3(40000, 20000, 40000))); RS.InstanceSetVisible(inst, false);
        glass = Make("glass", ", depth_test_disabled, fog_disabled"); glass.RenderPriority = 100; pane = new MeshInstance3D { Mesh = quad, MaterialOverride = glass, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 16000 }; parent.AddChild(pane);
    }
    /// at: the camera in the world (m), so that a scene drawn round a new middle isn't taken for speed
    public void Show(Godot.Environment env, float wet, float rain, float windX, float windY, Vector3 cam, Vector3 at, float focal, float aspect, bool cab, float speed, Vector3 air, bool still, bool shore)
    {
        double now = GameThread.Now, dt = now - wasAt; if (dt > .002) { var v = (at - was) / (float)dt; going = dt > .5 || v.Length() > 150 || still ? Vector3.Zero : going.Lerp(v, .2f); was = at; wasAt = now; } clock = still ? 40 : now % 3600;
        RS.GlobalShaderParameterSet("pm_wet", new Vector4(wet, rain, (float)clock, 0)); bool on = rain > .02f; if (on != falls) { falls = on; RS.InstanceSetVisible(inst, on); } pane.Visible = on && cab;
        if (on) { fall.SetShaderParameter("cam", cam); fall.SetShaderParameter("wind", new Vector3(windX, 0, windY) * .1f); fall.SetShaderParameter("going", going); fall.SetShaderParameter("air", air); fall.SetShaderParameter("focal_px", focal); fall.SetShaderParameter("cab", cab ? 1 : 0); glass.SetShaderParameter("aspect", aspect); glass.SetShaderParameter("speed", speed); }
        bool mirror = Mirrors && (wet > .04f || shore); if (env.SsrEnabled != mirror) { env.SsrEnabled = mirror; env.SsrMaxSteps = 72; env.SsrFadeIn = .12f; env.SsrFadeOut = 2; env.SsrDepthTolerance = .6f; }
    }
    public void Clear() { RS.FreeRid(inst); RS.FreeRid(multi); }
}
