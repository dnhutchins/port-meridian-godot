using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Godot;
using RS = Godot.RenderingServer;

namespace PortMeridian;

/// What the picture may cost: four levels, and every part of them by itself (Main.Costs measures each).
public sealed record Quality
{
    public float Scale = 1;         // the picture is drawn at this share of the window's size and made sharp again
    public int Msaa = 4;            // smooth edges: samples a pixel; 0: smoothed afterwards
    public int Shadow = 4096, ShadowFar = 500, Splits = 4, Soft = 3;   // the sun's shadows: how fine, how far (m), in how many rings, how soft
    public int LampShadows = 6;     // street lamps that cast them
    public bool Corners = true;     // the dark in corners (SSAO)
    public string Back = "screen";  // light that comes back from walls: Main.Bounced
    public int Mirror = 2;          // the wet street: 0 lamps only, 1 at half size, 2 in full
    public bool Rooms = true;       // behind windows; without them a lit window is one colour
    public float Trees = 1;         // how far their finer kinds reach
    public int Rain = 9000;         // streaks
    public bool Cover = true;       // rain stops at what is overhead

    public static readonly string[] Names = ["low", "medium", "high", "best"];
    public static Quality Of(string name) => name switch
    {
        "low" => new() { Scale = .67f, Msaa = 0, Shadow = 2048, ShadowFar = 160, Splits = 2, Soft = 1, LampShadows = 0, Corners = false, Back = "plain", Mirror = 0, Rooms = false, Trees = .45f, Rain = 3000, Cover = false },
        "medium" => new() { Msaa = 2, Shadow = 2048, ShadowFar = 300, Soft = 2, LampShadows = 2, Back = "plain", Mirror = 1, Trees = .7f, Rain = 6000 },
        "high" => new() { Msaa = 2, ShadowFar = 300, Soft = 2, LampShadows = 3, Mirror = 1 },   // (from the owner's table, 2026-12-28: at night `high` cost as much as `best`)
        _ => new()
    };
    // By the card's name, as the game chooses its view distance (reach.js). An unknown one gets medium: too plain is put right with a key, too slow is a bad first look.
    static readonly Regex Weak = new(@"intel(?!.*\barc\b)|\buhd\b|\biris\b|llvmpipe|swiftshader|radeon( rx)? ?(vega \d+ )?graphics|\bvega (3|6|7|8|10|11)\b|\bmx ?\d{3}\b|geforce (gt|[2-7]\d\d)\b|\bgtx [4-8]\d\d", RegexOptions.IgnoreCase),
        Strong = new(@"\brtx (?!2050|3050|4050)\d{4}|\brtx pro|radeon rx (6[6-9]|7[6-9]|9\d)\d\d|\bgtx 1080 ti", RegexOptions.IgnoreCase);
    public static string For(string card) => Weak.IsMatch(card) ? "low" : Strong.IsMatch(card) ? "high" : "medium";

    static string Kept => ProjectSettings.GlobalizePath("user://quality.txt");
    public static string Saved() { try { var s = File.ReadAllText(Kept).Trim(); return Array.IndexOf(Names, s) >= 0 ? s : null; } catch (IOException) { return null; } }
    public static void Save(string name) { try { File.WriteAllText(Kept, name + "\n"); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { GD.Print("the quality couldn't be saved: " + e.Message); } }

    /// Each part turned off, or down, by itself: what Main.Costs measures.
    public IEnumerable<(string, Quality)> Without()
    {
        yield return ("drawn at 67% of the size", this with { Scale = .67f }); yield return ("edges: 2 samples, not 4", this with { Msaa = 2 }); yield return ("edges: smoothed afterwards", this with { Msaa = 0 });
        yield return ("sun's shadows: 2048, two rings, 160 m", this with { Shadow = 2048, ShadowFar = 160, Splits = 2, Soft = 1 }); yield return ("no lamp shadows", this with { LampShadows = 0 }); yield return ("no dark corners (SSAO)", this with { Corners = false });
        yield return ("no light back from walls (SSIL)", this with { Back = "plain" }); yield return ("wet street mirrors at half size", this with { Mirror = 1 }); yield return ("wet street mirrors lamps only", this with { Mirror = 0 });
        yield return ("no rooms behind windows", this with { Rooms = false }); yield return ("finer trees half as far", this with { Trees = .45f }); yield return ("a third of the rain", this with { Rain = 3000 }); yield return ("rain falls through roofs", this with { Cover = false });
    }

    /// What isn't one of Main's own things.
    public void Sun(DirectionalLight3D sun, bool moon)
    {   // the moon's light is a fiftieth of the sun's: its shadows close by are enough, and four rings of them cost a sixth of a night's picture
        sun.DirectionalShadowMaxDistance = moon ? Math.Min(ShadowFar, 120) : ShadowFar; sun.DirectionalShadowMode = Splits > 2 && !moon ? DirectionalLight3D.ShadowMode.Parallel4Splits : DirectionalLight3D.ShadowMode.Parallel2Splits;
    }
    public void Apply(Viewport v, DirectionalLight3D sun, Godot.Environment env, bool moon)
    {
        v.Scaling3DMode = Scale < 1 ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear; v.Scaling3DScale = Scale; v.Msaa3D = Msaa >= 4 ? Viewport.Msaa.Msaa4X : Msaa >= 2 ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled; v.ScreenSpaceAA = Msaa > 0 ? Viewport.ScreenSpaceAAEnum.Disabled : Viewport.ScreenSpaceAAEnum.Fxaa;
        RS.DirectionalShadowAtlasSetSize(Shadow, false); RS.DirectionalSoftShadowFilterSetQuality((RS.ShadowQuality)Soft); RS.PositionalSoftShadowFilterSetQuality((RS.ShadowQuality)Math.Min(Soft, 2)); Sun(sun, moon);
        env.SsaoEnabled = Corners; RS.EnvironmentSetSsrHalfSize(Mirror == 1); RS.GlobalShaderParameterSet("pm_rooms", Rooms ? 1f : 0f);
    }
}
