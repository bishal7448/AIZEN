using Aizen.Voice;
using Windows.Media.SpeechSynthesis;
namespace Aizen.VoiceLab;

/// <summary>
/// How reliably the spoken orders ("stop", "go to sleep", "stay in background", "stop listening") are heard on this PC, and how often
/// ordinary talk sets one off. Every Windows voice installed says each one at three speeds, plain, quiet and over noise.
/// Made-up voices, not a microphone in a room, so it is a floor to tune against, not a promise.
/// </summary>
public static class Orders
{
    static readonly Lock Ready = new();
    public static async Task Run(bool deafOnly = false, bool tail = false)
    {
        var rnd = new Random(1); var voices = SpeechSynthesizer.AllVoices.Where(v => v.Language.StartsWith("en", StringComparison.OrdinalIgnoreCase)).ToList();
        async Task<float[]> Say(string text, VoiceInformation v, double rate)
        {
            using var s = new SpeechSynthesizer { Voice = v }; s.Options.SpeakingRate = rate; using var o = await s.SynthesizeTextToStreamAsync(text); using var m = new MemoryStream(); await o.AsStreamForRead().CopyToAsync(m);
            var f = Path.GetTempFileName(); try { await File.WriteAllBytesAsync(f, m.ToArray()); var (a, r) = Wav.Read(f); return Wav.Resample(a, r, Mic.Rate); } finally { File.Delete(f); }
        }
        float[] Pad(float[] a, double gain = 1, double noise = 0) { var p = new float[a.Length + Mic.Rate * 2]; for (int i = 0; i < a.Length; i++) p[i + Mic.Rate] = (float)(a[i] * gain); if (noise > 0) for (int i = 0; i < p.Length; i++) p[i] += (float)((rnd.NextDouble() * 2 - 1) * noise); return p; }
        static List<string> Heard(float[] a) { using var e = new Ears(false); lock (Ready) e.EnableWake(true); var got = new List<string>(); var g = new OrderGate(); double t = 0; e.Ordered += o => { if (g.Heard(o, t) is { } x) got.Add(x); }; e.Woken += () => got.Add("name"); for (int i = 0; i + Mic.Frame <= a.Length; i += Mic.Frame) { t = i / (double)Mic.Rate; e.Hear(a[i..(i + Mic.Frame)]); if (g.Frame(e.Hearing, t) is { } x) got.Add(x); } return got; }

        (string Want, string Say)[] said = [("stop", "Stop."), ("stop", "Stop!"), ("stop", "Stop talking."), ("sleep", "Go to sleep."), ("sleep", "That's all."), ("sleep", "Okay, that's all."),
            ("background", "Stay in background."), ("background", "Stay in the background."), ("deaf", "Stop listening.")];
        if (deafOnly) said = [.. said.Where(x => x.Want == "deaf")]; if (tail) said = [.. said.Where(x => x.Want is "deaf" or "stop")];
        string[] talk = ["I was attaching the camera to the tripod when the battery died, and it took me an hour to find the charger.", "The bus stop is near the shop, so we stopped there on the way to the hotel and slept early.",
            "Put the background music a bit lower and stay on the topic of the launch, because that is all we need today.", "Can you tell me about Isaac Newton and his laws of motion, and why the apple story matters?",
            "Let us go to the store after the meeting, it's on the way, and I'll get the sleeping bag for the trip.", "The listening test is at four, and the stopwatch needs a new battery before then.",
            "Open Chrome and search for the weather in Kolkata for the next three days.", "Write a short email to Riya saying the video is ready and I will send the link tonight."];
        var calls = new List<(string Want, string How, float[] Sound)>(); var other = new List<(string What, float[] Sound)>();
        foreach (var v in voices)
            foreach (var rate in tail ? new[] { 1.0 } : new[] { .85, 1.0, 1.25 })
            {
                foreach (var (want, text) in said) { var a = await Say(text, v, rate); calls.Add((want, "plain", Pad(a))); calls.Add((want, "quiet", Pad(a, .2))); calls.Add((want, "noisy", Pad(a, .35, .01))); }
                if (rate == 1.0 && !deafOnly) foreach (var t in talk) other.Add((t[..24], Pad(await Say(t, v, rate))));
            }
        var sec = Math.Max(1, other.Sum(x => x.Sound.Length)) / (double)Mic.Rate; Console.WriteLine($"{voices.Count} voices: {string.Join(", ", voices.Select(v => v.DisplayName))}. {calls.Count} orders, {sec:0} s of other talk");
        foreach (var (boost, sure, tb, ts) in tail ? new[] { (2.0f, .10f, 2.0f, .10f), (2.0f, .10f, 1.0f, .25f), (2.0f, .10f, 1.0f, .4f) } : new[] { (2.0f, .10f, Ears.TailBoost, Ears.TailSure) })
        {
            Ears.Boost = boost; Ears.Sure = sure; Ears.TailBoost = tb; Ears.TailSure = ts; Console.Write($"tail {tb}/{ts}: ");
            var got = calls.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(x => (x.Want, x.How, Got: Heard(x.Sound))).ToList();
            var bad = other.AsParallel().AsOrdered().WithDegreeOfParallelism(4).Select(x => (x.What, Got: Heard(x.Sound).Where(g => g != "name").ToList())).ToList();
            Console.WriteLine($"boost {boost} sure {sure}: " + string.Join(" | ", got.GroupBy(x => x.Want).Select(g => $"{g.Key} {g.Count(x => x.Got.Contains(g.Key))}/{g.Count()} (wrong {g.Count(x => x.Got.Any(o => o != g.Key && o != "name" && !(g.Key == "deaf" && o == "stop")))})")) +
                $" | in other talk: \"stop\" {bad.Sum(x => x.Got.Count(o => o == "stop"))} (acts only while AIZEN talks), other orders {bad.Sum(x => x.Got.Count(o => o != "stop"))}, in {sec:0} s: " + string.Join("; ", bad.Where(x => x.Got.Count > 0).GroupBy(x => x.What).Select(g => $"{g.Key}… {string.Join(",", g.SelectMany(x => x.Got))}")));
            foreach (var g in got.GroupBy(x => (x.Want, x.How))) Console.WriteLine($"   {g.Key.Want,-10} {g.Key.How,-6} {g.Count(x => x.Got.Contains(g.Key.Want))}/{g.Count()}");
        }
    }
}
