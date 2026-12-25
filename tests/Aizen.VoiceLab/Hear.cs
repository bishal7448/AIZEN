using Aizen.Core;
using Aizen.Voice;
using SherpaOnnx;
using Windows.Media.SpeechSynthesis;
namespace Aizen.VoiceLab;

/// <summary>What the wake-word model really hears when every Windows voice says the name, in its own word pieces, so the spellings can follow.</summary>
public static class Hear
{
    public static async Task Run(string[] say)
    {
        var k = Path.Combine(Paths.Models, "audio", "sherpa-onnx-kws-zipformer-gigaspeech-3.3M-2024-01-01") + "\\";
        var c = new OnlineRecognizerConfig(); c.FeatConfig.SampleRate = 16000; c.FeatConfig.FeatureDim = 80; c.ModelConfig.Transducer.Encoder = k + "encoder-epoch-12-avg-2-chunk-16-left-64.int8.onnx"; c.ModelConfig.Transducer.Decoder = k + "decoder-epoch-12-avg-2-chunk-16-left-64.onnx";
        c.ModelConfig.Transducer.Joiner = k + "joiner-epoch-12-avg-2-chunk-16-left-64.int8.onnx"; c.ModelConfig.Tokens = k + "tokens.txt"; c.DecodingMethod = "modified_beam_search"; c.MaxActivePaths = 4; using var r = new OnlineRecognizer(c);
        if (say.Length > 0 && say[0] == "files") { foreach (var p in say[1..]) { var raw = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(File.ReadAllBytes(p)).ToArray(); using var st0 = r.CreateStream(); st0.AcceptWaveform(16000, [.. new float[8000], .. Wav.Resample(raw, 24000, 16000), .. new float[16000]]); st0.InputFinished(); while (r.IsReady(st0)) r.Decode(st0); Console.WriteLine($"{Path.GetFileName(p),-22} {string.Join(" ", r.GetResult(st0).Tokens).Replace("\u2581", "_")}"); } return; }
        var seen = new Dictionary<string, List<string>>();
        foreach (var v in SpeechSynthesizer.AllVoices.Where(v => v.Language.StartsWith("en", StringComparison.OrdinalIgnoreCase)))
            foreach (var (text, rate) in say.Length > 0 ? say.SelectMany(t => new[] { (t, 1.0), (t, .85), (t, 1.25) }).ToArray() : new[] { ("Aizen.", 1.0), ("Aizen?", 1.0), ("Hey Aizen.", 1.0), ("Aizen.", .85), ("Aizen.", 1.25), ("Aizen, open Chrome.", 1.0) })
            {
                using var s = new SpeechSynthesizer { Voice = v }; s.Options.SpeakingRate = rate; using var o = await s.SynthesizeTextToStreamAsync(text); using var m = new MemoryStream(); await o.AsStreamForRead().CopyToAsync(m);
                var f = Path.GetTempFileName(); float[] a; try { await File.WriteAllBytesAsync(f, m.ToArray()); var (x, rt) = Wav.Read(f); a = Wav.Resample(x, rt, 16000); } finally { File.Delete(f); }
                using var st = r.CreateStream(); st.AcceptWaveform(16000, [.. new float[8000], .. a, .. new float[16000]]); st.InputFinished(); while (r.IsReady(st)) r.Decode(st);
                var tok = string.Join(" ", r.GetResult(st).Tokens.TakeWhile(q => !q.Contains("OPEN") && q != "▁O")); (seen.TryGetValue(tok, out var l) ? l : seen[tok] = []).Add($"{v.DisplayName.Replace("Microsoft ", "")} {text} x{rate}");
            }
        foreach (var (t, who) in seen.OrderByDescending(x => x.Value.Count)) Console.WriteLine($"{who.Count,2}  {t.Replace("\u2581", "_"),-28} {string.Join("; ", who.Take(4))}");
    }
}
