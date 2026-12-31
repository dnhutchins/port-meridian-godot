using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Godot;
namespace PortMeridian;

/// What is heard: the effects (Synth.cs, on a thread of its own that never waits for a step or a frame) and the radio's two players.
/// The game's thread gives orders (audio.js) and asks how late it is there; Godot's plays files, and gives the synth's samples to the card.
public sealed partial class Sound : Node
{
    public readonly Synth Synth = new(); readonly string music; AudioStreamPlayer fx; AudioStreamGeneratorPlayback into; System.Threading.Thread thread; volatile bool stop; public int Gaps; public double Took;   // ms for a second of sound
    const float Ahead = .055f;   // s: how much lies ready. A step of 50 ms holds back an order, not the sound. (Without a sound card Godot fetches 85 ms at once)
    public Sound(string music) { this.music = music; Name = "Sound"; }
    public override void _Ready()
    {
        foreach (var n in new[] { "Effects", "Radio" }) { int i = AudioServer.BusCount; AudioServer.AddBus(); AudioServer.SetBusName(i, n); AudioServer.SetBusSend(i, "Master"); } AudioServer.AddBusEffect(AudioServer.GetBusIndex("Radio"), low);
        fx = new AudioStreamPlayer { Stream = new AudioStreamGenerator { MixRate = Synth.Rate, BufferLength = AudioServer.GetDriverName() == "Dummy" ? .3f : Ahead }, Bus = "Effects" }; AddChild(fx); Synth.Ready(); fx.Play(); into = (AudioStreamGeneratorPlayback)fx.GetStreamPlayback(); thread = new System.Threading.Thread(Run) { IsBackground = true, Name = "sound", Priority = ThreadPriority.Highest }; thread.Start();
    }
    void Run()
    {
        var l = new float[8192]; var r = new float[8192]; long skips = 0; int room = into.GetFramesAvailable(), full = AudioServer.GetDriverName() == "Dummy" ? room : (int)(.05 * Synth.Rate);   // (Godot makes the store as large as the next power of two: 85 ms. Kept no fuller than 50, or everything is heard late)
        try
        {
            while (!stop)
            {
                int free = Math.Min(full - (room - into.GetFramesAvailable()), 2048) / Synth.Block * Synth.Block; if (free <= 0) { System.Threading.Thread.Sleep(3); continue; }
                double t = GameThread.Now; for (int i = 0; i < free; i += Synth.Block) Synth.Render(l, r, i); Took += ((GameThread.Now - t) * 1000 / (free / (double)Synth.Rate) - Took) * .02; var v = new Vector2[free]; for (int i = 0; i < free; i++) v[i] = new(l[i], r[i]); into.PushBuffer(v); long s = into.GetSkips(); if (s != skips) { if (s > skips && Synth.Time > 1) { Gaps++; full = Math.Min(room, full + Synth.Rate / 100); }   /* this machine needs more ready: 10 ms, up to 85 */ skips = s; }
            }
        }
        catch (Exception e) { if (!stop) GD.PushError("the sound stopped: " + e); }
    }
    public void End() { stop = true; thread?.Join(500); }

    // ---- how loud: each of the three from 0 to 1, by the ear's measure
    public static void Loud(double all, double effects, double radio) { foreach (var (n, v) in new[] { ("Master", all), ("Effects", effects), ("Radio", radio) }) { int i = AudioServer.GetBusIndex(n); if (i < 0) continue; AudioServer.SetBusMute(i, v <= 0); AudioServer.SetBusVolumeDb(i, (float)Mathf.LinearToDb(Math.Max(1e-4, v * v))); } }

    // ---- the radio: orders from the game's thread, done here on Godot's
    sealed class Deck { public AudioStreamPlayer P; public string Src = ""; public double Seek; public bool Want, Loaded; public float Vol; public volatile int State; public double At, Long; }   // State: 0 quiet, 1 plays, 2 at its end, 3 can't
    readonly List<Deck> decks = []; readonly ConcurrentQueue<(int i, int what, double v, string s)> orders = new(); readonly ConcurrentQueue<(Deck d, string src, AudioStream a)> loaded = new(); readonly AudioEffectLowPassFilter low = new() { CutoffHz = 20000, Resonance = .5f, Db = AudioEffectFilter.FilterDB.Filter12Db };
    Deck Of(int i) { lock (decks) { while (decks.Count <= i) decks.Add(new Deck()); return decks[i]; } }
    public void Order(int i, int what, double v, string s) { var d = Of(i); if (what == 0) { d.State = 0; d.At = d.Long = 0; } else if (what == 2) d.At = v; orders.Enqueue((i, what, v, s)); } public double At(int i) => Of(i).At; public double Long(int i) => Of(i).Long; public int State(int i) => Of(i).State;
    double cut = 20000, cutTo = 20000, cutIn = .1, out_ = 1, outTo = 1; public void Muffle(int which, double v, double tau) { if (which == 1) { cutTo = v; cutIn = tau; } else outTo = v; }
    public string Playing() { lock (decks) { foreach (var d in decks) if (d.P is { Playing: true }) return $"{Path.GetFileName(d.Src)} at {d.At:F1} of {d.Long:F0} s, loudness {d.Vol:F2}"; } return "nothing"; }
    public override void _Process(double delta)
    {
        while (orders.TryDequeue(out var o))
        {
            var d = Of(o.i); if (d.P == null) { d.P = new AudioStreamPlayer { Bus = "Radio" }; AddChild(d.P); var q = d; d.P.Finished += () => { if (q.Want) { q.Want = false; q.State = 2; } }; }
            switch (o.what)
            {
                case 0: d.Want = false; d.P.Stop(); d.P.Stream = null; d.Src = o.s; d.Loaded = false; d.Seek = 0; { string f = Path.Combine(music, Path.GetFileName(o.s)), src = o.s; System.Threading.Tasks.Task.Run(() => { AudioStream a = null; try { if (File.Exists(f)) { var b = File.ReadAllBytes(f); a = b.Length < 1000 ? null : b[0] == 'O' && b[1] == 'g' ? AudioStreamOggVorbis.LoadFromBuffer(b) : b[0] == 'R' && b[1] == 'I' ? AudioStreamWav.LoadFromBuffer(b) : new AudioStreamMP3 { Data = b }; if (a != null && a.GetLength() <= 0) a = null; } } catch (Exception e) { GD.Print("the radio: " + e.Message); } loaded.Enqueue((d, src, a)); }); } break;
                case 1: d.Vol = (float)o.v; break; case 2: d.Seek = o.v; if (d.P.Playing) d.P.Seek((float)o.v); break;
                case 3: d.Want = true; d.State = 1; if (d.Loaded) { if (d.P.StreamPaused) d.P.StreamPaused = false; else if (!d.P.Playing) d.P.Play((float)d.Seek); } break; case 4: d.Want = false; d.State = 0; d.P.StreamPaused = true; break;
            }
        }
        while (loaded.TryDequeue(out var q)) { if (q.d.Src != q.src) continue; if (q.a == null) { q.d.State = 3; q.d.Want = false; continue; } q.d.P.Stream = q.a; q.d.P.StreamPaused = false; q.d.Long = q.a.GetLength(); q.d.Loaded = true; if (q.d.Want) q.d.P.Play((float)q.d.Seek); }
        double k = 1 - Math.Exp(-delta / Math.Max(.01, cutIn)); cut += (cutTo - cut) * k; out_ += (outTo - out_) * k; low.CutoffHz = (float)Math.Clamp(cut, 20, 20000);
        foreach (var d in decks) if (d.P != null) { d.P.VolumeDb = Mathf.LinearToDb((float)Math.Max(1e-5, d.Vol * out_ * .9)); if (d.P.Playing && !d.P.StreamPaused) d.At = d.P.GetPlaybackPosition(); }
    }
}
