using Aizen.Voice;
using Windows.Media.SpeechSynthesis;
namespace Aizen.VoiceLab;

/// <summary>
/// How soon "Yes?" can start after the name is said, on this PC: from the end of the name to the spotter hearing it, then to the
/// speech detector agreeing the owner has stopped (AIZEN says nothing over a request that follows straight on). Every Windows voice.
/// </summary>
public static class Answering
{
    public static async Task Run()
    {
        var voices = SpeechSynthesizer.AllVoices.Where(v => v.Language.StartsWith("en", StringComparison.OrdinalIgnoreCase)).ToList(); var spot = new List<double>(); var answer = new List<double>(); int missed = 0;
        foreach (var v in voices)
            foreach (var (text, rate) in new[] { ("Aizen.", 1.0), ("Aizen?", 1.0), ("Hey Aizen.", 1.0), ("Jarvis.", 1.0), ("Aizen.", .85), ("Aizen.", 1.25) })
            {
                using var s = new SpeechSynthesizer { Voice = v }; s.Options.SpeakingRate = rate; using var o = await s.SynthesizeTextToStreamAsync(text); using var m = new MemoryStream(); await o.AsStreamForRead().CopyToAsync(m);
                var f = Path.GetTempFileName(); float[] a; try { await File.WriteAllBytesAsync(f, m.ToArray()); var (x, r) = Wav.Read(f); a = Wav.Resample(x, r, Mic.Rate); } finally { File.Delete(f); }
                int last = a.Length - 1; while (last > 0 && Math.Abs(a[last]) < .01f) last--; var p = new float[Mic.Rate + a.Length + Mic.Rate * 2]; Array.Copy(a, 0, p, Mic.Rate, a.Length); double end = (Mic.Rate + last) / (double)Mic.Rate;
                using var e = new Ears(false); e.EnableWake(true); double t = 0, woke = -1, quiet = -1; e.Woken += () => { if (woke < 0) woke = t; };
                for (int i = 0; i + Mic.Frame <= p.Length; i += Mic.Frame) { t = (i + Mic.Frame) / (double)Mic.Rate; e.Hear(p[i..(i + Mic.Frame)]); if (woke >= 0 && quiet < 0 && !e.Hearing) quiet = t; }
                if (woke < 0) { missed++; Console.WriteLine($"  missed: {v.DisplayName} \"{text}\" x{rate}"); continue; }
                spot.Add((woke - end) * 1000); answer.Add((Math.Max(woke, quiet) - end) * 1000);
            }
        // and how often ordinary talk wakes it
        string[] talk = ["I was attaching the camera to the tripod when the battery died, and it took me an hour to find the charger.", "The bus stop is near the shop, so we stopped there on the way to the hotel and slept early.",
            "Put the background music a bit lower and stay on the topic of the launch, because that is all we need today.", "Can you tell me about Isaac Newton and his laws of motion, and why the apple story matters?",
            "Let us go to the store after the meeting, it's on the way, and I'll get the sleeping bag for the trip.", "As in the last season, the Asian team is in the final, and that is an easy win.",
            "Open Chrome and search for the weather in Kolkata for the next three days.", "His son is in Hazen, the easy one, and it is an essay on the season."];
        int falseWakes = 0; double talked = 0;
        foreach (var v in voices) foreach (var text in talk)
        {
            using var s = new SpeechSynthesizer { Voice = v }; using var o = await s.SynthesizeTextToStreamAsync(text); using var m = new MemoryStream(); await o.AsStreamForRead().CopyToAsync(m);
            var f = Path.GetTempFileName(); float[] a; try { await File.WriteAllBytesAsync(f, m.ToArray()); var (x, r) = Wav.Read(f); a = Wav.Resample(x, r, Mic.Rate); } finally { File.Delete(f); }
            using var e = new Ears(false); e.EnableWake(true); var n = 0; e.Woken += () => n++; for (int i = 0; i + Mic.Frame <= a.Length; i += Mic.Frame) e.Hear(a[i..(i + Mic.Frame)]); falseWakes += n; talked += a.Length / (double)Mic.Rate; if (n > 0) Console.WriteLine($"  woken by: {v.DisplayName} \"{text[..30]}…\" x{n}");
        }
        Console.WriteLine($"woken by ordinary talk: {falseWakes} times in {talked:0} s");
        static string P(List<double> l) { var o = l.Order().ToArray(); return $"median {o[o.Length / 2]:0} ms, 90% under {o[(int)(o.Length * .9)]:0} ms, worst {o[^1]:0} ms"; }
        Console.WriteLine($"{voices.Count} voices, {spot.Count + missed} calls, {missed} missed");
        Console.WriteLine($"name heard, after the name ends: {P(spot)}");
        Console.WriteLine($"\"Yes?\" may start, after the name ends: {P(answer)} (plus about 60 ms for the speakers)");
    }
}
