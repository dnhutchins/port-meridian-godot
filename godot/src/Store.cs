using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
namespace PortMeridian;

/// What is kept between two games: the browser's storage, a file for each thing in it (a city's game, your money and garage, the last city). A file is written anew
/// beside the one that is there, brought to the disk whole, and only then takes its place; the one before stays as `.old`. So whenever the game ends, even in the
/// middle of writing, a whole one is there (`--check-saves`).
public sealed class Store
{
    readonly string dir; readonly ConcurrentDictionary<string, string> want = new(); readonly AutoResetEvent some = new(false); readonly ManualResetEventSlim idle = new(true); public volatile bool Failing; readonly Thread thread; volatile bool stop;
    public Store(string dir) { this.dir = dir; try { Directory.CreateDirectory(dir); } catch (Exception e) { Failing = true; Say(e); } thread = new Thread(Run) { IsBackground = true, Name = "saves" }; thread.Start(); }
    public string Folder => dir;
    static void Say(Exception e) => Console.Error.WriteLine("the saves: " + e.Message);
    string At(string key) => Path.Combine(dir, Uri.EscapeDataString(key) + ".json");

    /// Everything, as one object. A file that can't be read gives way to the one before it, and is put aside as `.broken`.
    public string All()
    {
        var all = new SortedDictionary<string, string>(StringComparer.Ordinal);
        try
        {
            var keys = new HashSet<string>(); foreach (var f in Directory.EnumerateFiles(dir)) { var n = Path.GetFileName(f); if (n.EndsWith(".json.old")) keys.Add(n[..^9]); else if (n.EndsWith(".json")) keys.Add(n[..^5]); }
            foreach (var k in keys) { string key = Uri.UnescapeDataString(k), at = At(key); var v = Whole(at); if (v == null && File.Exists(at)) { Console.Error.WriteLine($"the saves: {k} can't be read, the one before is taken"); File.Move(at, at + ".broken", true); } if ((v ??= Whole(at + ".old")) != null) all[key] = v; }
        }
        catch (Exception e) { Say(e); }
        return JsonSerializer.Serialize(all);
    }
    static string Whole(string file) { try { var s = File.ReadAllText(file); if (s.Length == 0) return null; using var _ = JsonDocument.Parse(s); return s; } catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return null; } }

    /// From the game's thread: noted, and written by another, so that no step waits for the disk. False when the last could not be written.
    public bool Keep(string key, string text) { idle.Reset(); want[key] = text; some.Set(); return !Failing; }
    void Run()
    {
        while (!stop)
        {
            some.WaitOne(500); foreach (var k in want.Keys) if (want.TryRemove(k, out var v)) try { if (v == null) { File.Delete(At(k)); File.Delete(At(k) + ".old"); } else Write(At(k), v); Failing = false; } catch (Exception e) { if (!Failing) Say(e); Failing = true; want.TryAdd(k, v); Thread.Sleep(300); }
            if (want.IsEmpty) idle.Set();
        }
    }
    public static void Write(string file, string text)
    {
        string next = file + ".new"; using (var f = new FileStream(next, FileMode.Create, System.IO.FileAccess.Write, FileShare.None, 1 << 16)) { f.Write(Encoding.UTF8.GetBytes(text)); f.Flush(true); }
        if (File.Exists(file)) File.Move(file, file + ".old", true); File.Move(next, file, true);
    }
    /// All of it on the disk, or `ms` gone by.
    public bool Flush(int ms) { some.Set(); return idle.Wait(ms); }
    /// A copy of everything, before something from outside comes in.
    public void Aside() { try { Flush(2000); var to = Path.Combine(dir, "before-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")); Directory.CreateDirectory(to); foreach (var f in Directory.EnumerateFiles(dir, "*.json")) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true); } catch (Exception e) { Say(e); } }

    /// `--check-saves=folder`: writes without end, until it is killed (.github/workflows/check.yml kills it, many times). `verify`: what is there must be whole.
    public static void Torture(string dir) { var s = new Store(dir); for (int n = 0; ; n++) { foreach (var k in new[] { "pm.cart.free-roam.profile", "pm.last.v1", "pm.cart.x.a city/ü" }) { var body = new string((char)('a' + n % 26), 200000 + n % 7 * 9000); s.Keep(k, $"{{\"n\":{n},\"sum\":{body.Length},\"body\":\"{body}\"}}"); } s.Flush(5000); if (n % 20 == 0) Console.WriteLine("written " + n); } }
    public static int Verify(string dir)
    {
        using var d = JsonDocument.Parse(new Store(dir).All()); int k = 0; foreach (var p in d.RootElement.EnumerateObject()) { using var v = JsonDocument.Parse(p.Value.GetString()!); var b = v.RootElement.GetProperty("body").GetString()!; if (b.Length != v.RootElement.GetProperty("sum").GetInt32() || b.Trim(b[0]).Length > 0) { Console.WriteLine("WRONG: " + p.Name); return 1; } k++; Console.Write($"{p.Name} at {v.RootElement.GetProperty("n").GetInt32()}; "); }
        Console.WriteLine(k == 3 ? "whole" : $"WRONG: {k} of 3 are there"); return k == 3 ? 0 : 1;
    }
}

/// The settings that are Godot's own (settings.json); weather, density and view distance are the game's, and lie with the saves.
public sealed class Settings
{
    public string Quality { get; set; } public bool Full { get; set; } = true; public bool Sync { get; set; } = true; public double Mouse { get; set; } = 1; public bool Hud { get; set; } = true; public double Size { get; set; } = 1; public double All { get; set; } = 1; public double Effects { get; set; } = 1; public double Radio { get; set; } = .58; public bool Told { get; set; }   // that the quality was chosen for the card
    static string file; public static bool Kept => file != null;
    public static Settings Load(string dir)
    {
        file = Path.Combine(dir, "settings.json"); foreach (var f in new[] { file, file + ".old" }) try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(f)) ?? new(); } catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        return new();
    }
    public void Save() { if (file != null) try { Store.Write(file, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })); } catch (Exception e) { Console.Error.WriteLine("the settings: " + e.Message); } }
}
