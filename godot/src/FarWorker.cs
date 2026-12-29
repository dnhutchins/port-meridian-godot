using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using Godot;
using Microsoft.ClearScript.V8;

namespace PortMeridian;

/// The browser game's far worker: it makes the towns beyond the streamed world with the same generator, so that their real
/// outlines, streets and lamps can be drawn from far off. A second V8 on a thread of its own; it talks with the game in text.
public sealed class FarWorker
{
    public readonly BlockingCollection<string> In = []; public readonly ConcurrentQueue<string> Out = new();
    public long Held;   // memory
    const long Most = 380L << 20;
    readonly Thread thread; volatile bool stop; V8ScriptEngine js;
    public FarWorker(string file) { thread = new Thread(() => Run(file), 64 << 20) { IsBackground = true, Name = "far towns", Priority = ThreadPriority.BelowNormal }; thread.Start(); }
    public void End() { stop = true; In.CompleteAdding(); js?.Interrupt(); thread.Join(3000); }

    void Run(string file)
    {
        try
        {
            string seed = null, code = File.ReadAllText(file); dynamic g = null; bool more = false; int asked = 0, told = 0;
            void Start()
            {
                js = new V8ScriptEngine(new V8RuntimeConstraints { MaxNewSpaceSize = 32, MaxOldSpaceSize = 2048 }, V8ScriptEngineFlags.AddPerformanceObject) { MaxRuntimeStackUsage = (UIntPtr)(48u << 20) };
                js.AddHostObject("host", new Host(this)); js.Execute("far-worker.js", code); g = js.Script; if (seed != null) g.__tell(seed);
            }
            Start();
            while (!stop)
            {   // a new wish list goes before the next town
                string s = null; if (more ? In.TryTake(out s) : In.TryTake(out s, Timeout.Infinite)) { if (s.Contains("\"t\":\"seed\"")) seed = s; g.__tell(s); asked++; } else if (!more) return;
                more = (bool)g.__more();
                // the generator remembers all the land it has ever looked at: 450 MB more after 200 km. Large and with nothing to do, it starts afresh from the same seed
                if (!more && Held > Most && asked > 20 && seed != null && In.Count == 0) { asked = 0; js.Dispose(); Start(); more = (bool)g.__more(); if (told++ < 3) GD.Print($"the far towns' engine began afresh at {Held >> 20} MB"); }
                var h = js.GetRuntimeHeapInfo(); Held = (long)(h.TotalPhysicalSize + h.TotalExternalSize);
            }
        }
        catch (Exception e) { if (!stop) { GD.PushError("the far towns' worker stopped: " + e.Message); Out.Clear(); } }
    }
    public sealed class Host(FarWorker w) { public void Say(string s) => w.Out.Enqueue(s); public void Log(string s) => GD.Print(s); }
}
