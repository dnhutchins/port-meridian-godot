using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
namespace PortMeridian;

/// Who holds the memory that is neither the game's engine nor C#: the C library's (Godot's and the graphics driver's own things), what the
/// driver maps of the card, files. And how the C library is told to give back what is let go (Linux with glibc only; elsewhere nothing happens).
static class Mem
{
    [StructLayout(LayoutKind.Sequential)] struct Info { public nuint Arena, OrdBlks, SmBlks, HBlks, HBlkHd, UsmBlks, FsmBlks, UOrdBlks, FOrdBlks, KeepCost; }
    [DllImport("libc.so.6")] static extern Info mallinfo2();
    [DllImport("libc.so.6")] static extern int mallopt(int what, int value);
    [DllImport("libc.so.6")] static extern int malloc_trim(nuint pad);

    public static void Setup()
    {
        if (!OperatingSystem.IsLinux() || System.Environment.GetEnvironmentVariable("PM_MALLOC") == "0") return;
        try { mallopt(-3, 256 << 10); mallopt(-1, 1 << 20); mallopt(-8, 4); } catch { }
    }
    public static void Trim() { try { malloc_trim(0); } catch { } }

    public static string Report()
    {
        if (!OperatingSystem.IsLinux()) return "";
        try
        {
            double card = 0, files = 0, shared = 0, anon = 0, heap = 0, all = 0; string kind = "";
            foreach (var l in File.ReadLines("/proc/self/smaps"))
            {
                if (l.StartsWith("Rss:")) { double mb = double.Parse(l.AsSpan(4, l.Length - 7), NumberStyles.Any, CultureInfo.InvariantCulture) / 1024; all += mb; switch (kind) { case "card": card += mb; break; case "file": files += mb; break; case "shared": shared += mb; break; case "heap": heap += mb; break; default: anon += mb; break; } }
                else if (l.Length > 20 && l.IndexOf('-') is > 5 and < 20 && !l.Contains(" kB"))
                {
                    var f = l.Split(' ', 6, StringSplitOptions.RemoveEmptyEntries); string p = f.Length > 5 ? f[5].Trim() : "";
                    kind = p.StartsWith("/dev/") && !p.StartsWith("/dev/shm") && !p.StartsWith("/dev/zero") ? "card" : p == "[heap]" ? "heap" : p.StartsWith("/memfd") || p.StartsWith("/dev/") || p.StartsWith("/SYSV") ? "shared" : p.StartsWith('/') ? "file" : "anon";
                }
            }
            var i = mallinfo2(); static double M(nuint v) => v / 1048576.0;
            return $"  by kind (at the end, {all:F0} MB): mapped from the card {card:F0}, shared {shared:F0}, files {files:F0}, the rest {anon + heap:F0}; of that the C library's {M(i.UOrdBlks) + M(i.HBlkHd):F0} in use and {M(i.FOrdBlks):F0} let go but kept\n";
        }
        catch (Exception e) { return "  by kind: " + e.Message + "\n"; }
    }
}
