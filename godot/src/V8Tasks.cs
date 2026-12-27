using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
namespace PortMeridian;

/// Spreads V8's clearing of memory over many steps of the game (docs/STAGE-0-DESIGN.md, section 8).
///
/// V8 goes through the memory in use in tasks of 1 ms, each of which asks for the next, meant to run between other work.
/// ClearScript runs them until there are none, so that all of it fell into one step, and V8's own helper threads had no time to
/// do it instead. ClearScript has no setting for it, but its library shows V8's insides by name: this puts itself where
/// ClearScript takes a task from V8, keeps them all, and runs a few after each step.
///
/// Nothing is touched unless the library is laid out just as expected; otherwise `State` says why, and V8 clears as ClearScript has it.
static unsafe class V8Tasks
{
    const string Lib = "ClearScriptV8.linux-x64.so", Runner = "V8ForegroundTaskRunner";
    public static string State = "not tried";
    public static bool On { get; private set; }

    static readonly Queue<nint> tasks = new(); static readonly object gate = new(); static nint mine;      // the game's own engine: the first to have a task. The far worker's is left to ClearScript, on its own thread
    static delegate* unmanaged<nint, nint*, nint, void> post, postAlone; static nint markingTask;
    [ThreadStatic] static int inside;

    [DllImport("libc", SetLastError = true)] static extern int mprotect(nint at, nuint size, int how);

    /// Before the first engine is made. `spread`: how long V8 may take over it, in ms (its own is 500), before using memory makes it hurry.
    public static void Install(int spread)
    {
        try
        {
            if (!OperatingSystem.IsLinux() || RuntimeInformation.ProcessArchitecture != Architecture.X64) { State = "only for Linux on x86-64"; return; }
            nint lib = NativeLibrary.Load(Lib, typeof(V8Tasks).Assembly, null); nint At(string name) => NativeLibrary.GetExport(lib, name);
            nint table = At("_ZTV22" + Runner) + 16;       // its functions: 0 idle tasks?, 1 2 tasks that run alone?, 3 4 ending, 5 post, 6 post one that runs alone
            const string args = "ESt10unique_ptrIN2v84TaskESt14default_deleteIS2_EERKNS1_14SourceLocationE";
            nint alone = At($"_ZNK22{Runner}23NonNestableTasksEnabledEv"), p = At($"_ZN22{Runner}12PostTaskImpl{args}"), pa = At($"_ZN22{Runner}23PostNonNestableTaskImpl{args}");
            var slot = (nint*)table; var time = (long*)At("_ZN4heap4base26IncrementalMarkingSchedule21kEstimatedMarkingTimeE");
            if (slot[1] != alone || slot[5] != p || slot[6] != pa) { State = "the library's table of functions isn't as expected"; return; }
            if (*time != 500_000) { State = $"V8's time for marking isn't as expected ({*time})"; return; }
            markingTask = At("_ZTVN2v88internal21IncrementalMarkingJob4TaskE") + 0x40;    // the part of the task that is a v8::Task: ending, ending and freeing, run
            post = (delegate* unmanaged<nint, nint*, nint, void>)p; postAlone = (delegate* unmanaged<nint, nint*, nint, void>)pa;
            Write(time, spread * 1000L);
            Write((long*)&slot[5], (long)(nint)(delegate* unmanaged<nint, nint*, nint, void>)&Post);
            Write((long*)&slot[6], (long)(nint)(delegate* unmanaged<nint, nint*, nint, void>)&PostAlone);
            On = true; State = "on";
        }
        catch (Exception e) when (e is EntryPointNotFoundException or DllNotFoundException or InvalidOperationException) { State = e.Message; }
    }
    static void Write(long* at, long v)
    {
        nint page = (nint)at & ~4095;
        if (mprotect(page, 4096, 3) != 0) throw new InvalidOperationException($"mprotect: {Marshal.GetLastPInvokeError()}");
        *at = v; mprotect(page, 4096, 1);        // read only again, as all three places were
    }

    // unique_ptr<Task> arrives as the address of a pointer; taking the task means leaving nothing there
    static bool Keep(nint me, nint* task)
    {
        if (Interlocked.CompareExchange(ref mine, me, 0) is var m && m != 0 && m != me) return false;
        nint t = *task; if (t == 0) return false;
        if (*(nint*)t == markingTask) *(int*)(t + 0x18) = 0;      // "the stack may hold objects" (1: it can't): these run while JavaScript waits for `host.Clear`
        lock (gate) tasks.Enqueue(t); *task = 0; return true;
    }
    [UnmanagedCallersOnly] static void Post(nint me, nint* task, nint where) { if (!Keep(me, task)) post(me, task, where); }
    [UnmanagedCallersOnly] static void PostAlone(nint me, nint* task, nint where) { if (!Keep(me, task)) postAlone(me, task, where); }

    public static double Took;       // ms, the last time
    public static bool Waiting { get { lock (gate) return tasks.Count > 0; } }

    /// On the game's thread, from inside a call out of JavaScript (the engine is entered and locked then).
    public static void Run(double ms)
    {
        if (inside > 0) return; inside++; long from = Stopwatch.GetTimestamp();
        try
        {
            long end = Stopwatch.GetTimestamp() + (long)(ms * Stopwatch.Frequency / 1000);
            do
            {
                nint t; lock (gate) if (!tasks.TryDequeue(out t)) return;
                var f = *(nint**)t; ((delegate* unmanaged<nint, void>)f[2])(t); ((delegate* unmanaged<nint, void>)f[1])(t);
            } while (Stopwatch.GetTimestamp() < end);
        }
        finally { inside--; Took = Stopwatch.GetElapsedTime(from).TotalMilliseconds; }
    }
}
