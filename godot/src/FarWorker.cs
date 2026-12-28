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
    readonly Thread thread; volatile bool stop; V8ScriptEngine js;
    public FarWorker(string file) { thread = new Thread(() => Run(file), 64 << 20) { IsBackground = true, Name = "far towns", Priority = ThreadPriority.BelowNormal }; thread.Start(); }
    public void End() { stop = true; In.CompleteAdding(); js?.Interrupt(); thread.Join(3000); }

    void Run(string file)
    {
        try
        {
            js = new V8ScriptEngine(new V8RuntimeConstraints { MaxNewSpaceSize = 32, MaxOldSpaceSize = 2048 }, V8ScriptEngineFlags.AddPerformanceObject) { MaxRuntimeStackUsage = (UIntPtr)(48u << 20) };
            js.AddHostObject("host", new Host(this)); js.Execute("far-worker.js", File.ReadAllText(file)); dynamic g = js.Script; bool more = false;
            while (!stop)
            {   // a new wish list goes before the next town
                string s = null; if (more ? In.TryTake(out s) : In.TryTake(out s, Timeout.Infinite)) g.__tell(s); else if (!more) return;
                more = (bool)g.__more(); var h = js.GetRuntimeHeapInfo(); Held = (long)(h.TotalPhysicalSize + h.TotalExternalSize);
            }
        }
        catch (Exception e) { if (!stop) { GD.PushError("the far towns' worker stopped: " + e.Message); Out.Clear(); } }
    }
    public sealed class Host(FarWorker w) { public void Say(string s) => w.Out.Enqueue(s); public void Log(string s) => GD.Print(s); }
}
