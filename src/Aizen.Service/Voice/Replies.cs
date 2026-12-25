using Aizen.Core;
using Aizen.Service;

namespace Aizen.Voice;

/// <summary>
/// The few words AIZEN says the instant it hears its name ("Yes?", "I'm here."), kept on this PC so they play at once, with no
/// internet. They are recorded once in the same Gemini voice that answers, when a key is present, and kept in the data folder
/// under that voice's name; until then, or without a key, they are made with Windows' own voice, which never leaves the PC.
/// </summary>
public sealed class Replies(Kernel k, Func<string, string, CancellationToken, IAsyncEnumerable<float[]>> windows)
{
    public static readonly string[] Words = ["Yes?", "I'm here.", "Yes, I'm listening."];
    readonly Dictionary<string, float[]> _clips = []; readonly Lock _gate = new(); int _next; volatile bool _making; DateTime _tried;
    string Voice => k.Settings.Get("voice.gemini", "Charon");
    string Folder => Path.Combine(Paths.Data, "voice", "replies", Voice);
    static string Name(string w) => new string([.. w.ToLowerInvariant().Where(char.IsLetter)]);

    /// <summary>The next reply to play, taking turns so it doesn't sound like a recording. Null until at least one is ready.</summary>
    public float[]? Next()
    {
        lock (_gate)
        {
            if (_clips.Count == 0) Load(); if (_clips.Count == 0) return null;
            var all = Words.Where(_clips.ContainsKey).ToArray(); return all.Length == 0 ? null : _clips[all[_next++ % all.Length]];
        }
    }
    public bool Recorded { get { lock (_gate) return Words.All(w => File.Exists(Path.Combine(Folder, Name(w) + ".raw"))); } }

    void Load()
    {
        foreach (var w in Words) { var f = Path.Combine(Folder, Name(w) + ".raw"); if (File.Exists(f)) _clips[w] = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(File.ReadAllBytes(f)).ToArray(); }
    }

    /// <summary>Makes whatever is missing: with Windows' voice at once, then in the Gemini voice when a key is present. Safe to call often.</summary>
    public async Task Prepare(CancellationToken c)
    {
        if (_making) return; _making = true;
        try
        {
            lock (_gate) if (_clips.Count == 0) Load();
            foreach (var w in Words) { lock (_gate) if (_clips.ContainsKey(w)) continue; var all = new List<float>(); await foreach (var s in windows(w, "en", c)) all.AddRange(s); if (all.Count > 0) lock (_gate) _clips.TryAdd(w, Trim([.. all])); }
            if (Recorded || !k.Secrets.Has("gemini") || DateTime.UtcNow - _tried < TimeSpan.FromHours(6)) return; _tried = DateTime.UtcNow;
            Directory.CreateDirectory(Folder);
            foreach (var w in Words)
            {
                var f = Path.Combine(Folder, Name(w) + ".raw"); if (File.Exists(f)) continue;
                var s = await Record(w, c); if (s == null || s.Length < Speaker.Rate / 5 || s.Length > Speaker.Rate * 3) { Log.Info($"couldn't record \"{w}\" in the Gemini voice; Windows' voice says it for now"); continue; }
                s = Trim(s); await File.WriteAllBytesAsync(f, System.Runtime.InteropServices.MemoryMarshal.AsBytes(s.AsSpan()).ToArray(), c); lock (_gate) _clips[w] = s;
            }
            Log.Info($"short replies ready in the {Voice} voice");
        }
        catch (Exception e) when (e is not OperationCanceledException) { Log.Error("short replies", e); }
        finally { _making = false; }
    }

    /// <summary>Asks Gemini, in a session of its own, to say exactly these words, and keeps the sound.</summary>
    async Task<float[]?> Record(string words, CancellationToken c)
    {
        using var l = new LiveSession(k.Secrets, k.Settings, k.Usage, k.Settings.Get("voice.model", "gemini-4-live"), new Continuity());
        var all = new List<float>(); var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        l.Audio += s => { lock (all) all.AddRange(s); }; l.TurnDone += () => done.TrySetResult(); l.Closed += _ => done.TrySetResult();
        try
        {
            await l.Connect("You are a voice actor recording short lines for an assistant. When given a line, say exactly that line once, warmly and calmly, as a reply to someone who just called your name. Say nothing else.", [], c);
            await l.Tell($"Line: {words}"); await done.Task.WaitAsync(TimeSpan.FromSeconds(15), c);
        }
        catch (Exception e) when (e is LiveClosed or TimeoutException) { Log.Info($"recording a reply: {e.Message}"); return null; }
        lock (all) return [.. all];
    }

    /// <summary>Takes off silence at both ends, keeping 30 ms, and fades the edges.</summary>
    static float[] Trim(float[] s)
    {
        int a = 0, b = s.Length - 1; while (a < b && Math.Abs(s[a]) < .01f) a++; while (b > a && Math.Abs(s[b]) < .01f) b--;
        a = Math.Max(0, a - Speaker.Rate * 3 / 100); b = Math.Min(s.Length - 1, b + Speaker.Rate * 3 / 100); var o = s[a..(b + 1)]; var f = Math.Min(o.Length / 4, Speaker.Rate / 200);
        for (int i = 0; i < f; i++) { o[i] *= i / (float)f; o[^(i + 1)] *= i / (float)f; } return o;
    }
}
