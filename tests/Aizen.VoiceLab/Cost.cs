using System.Diagnostics;
using Aizen.Voice;
namespace Aizen.VoiceLab;
/// <summary>What listening for the name all day costs: processor time per second of sound, through the same ears the app uses.</summary>
public static class Cost
{
    public static void Run()
    {
        var rnd = new Random(3); var a = new float[Mic.Rate * 120]; for (int i = 0; i < a.Length; i++) a[i] = (float)((rnd.NextDouble() * 2 - 1) * .01 + .05 * Math.Sin(i * .03) * (i / Mic.Rate % 3 == 0 ? 1 : 0));
        using var e = new Ears(false); e.EnableWake(true); for (int i = 0; i + Mic.Frame <= Mic.Rate * 5; i += Mic.Frame) e.Hear(a[i..(i + Mic.Frame)]);
        var p = Process.GetCurrentProcess(); var cpu0 = p.TotalProcessorTime; var w = Stopwatch.StartNew();
        for (int i = 0; i + Mic.Frame <= a.Length; i += Mic.Frame) e.Hear(a[i..(i + Mic.Frame)]);
        p.Refresh(); var cpu = (p.TotalProcessorTime - cpu0).TotalSeconds; var secs = a.Length / (double)Mic.Rate;
        Console.WriteLine($"{secs:0} s of sound took {cpu:0.00} s of processor time: {cpu / secs * 100:0.0}% of one core, {cpu / secs * 100 / Environment.ProcessorCount:0.00}% of this PC's {Environment.ProcessorCount} threads");
    }
}
