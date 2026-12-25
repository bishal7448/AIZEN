using Aizen.Voice;
using Xunit;

namespace Aizen.Tests;

/// <summary>Speech that arrives in bursts, late and early, as it does over the internet, must still be heard without breaks.</summary>
public class SmootherTests
{
    const int Rate = 24000, Tick = 240; // the speaker asks for 10 ms at a time

    /// <summary>Words of 0.3 s with 0.12 s of quiet between them, so a pause has somewhere natural to go.</summary>
    static float[] Speech(double seconds)
    {
        var s = new float[(int)(seconds * Rate)];
        for (int i = 0; i < s.Length; i++) { var t = i / (double)Rate; var inWord = t % .42 < .30; s[i] = inWord ? (float)(.3 * Math.Sin(t * 2 * Math.PI * 220)) : 0; }
        return s;
    }

    /// <summary>Plays a reply through the smoother: pieces of 0.2 s arrive at the given times, the speaker pulls every 10 ms. Returns the pauses heard after the start and the samples played.</summary>
    static (List<double> Gaps, List<(double At, float Last)> Stops, int Played, double FirstSound) Run(float[] audio, IReadOnlyList<double> arrivals, double most = 2.5, bool end = true, double head = 1.2)
    {
        var s = new Smoother(Rate, () => most) { First = head }; var gaps = new List<double>(); s.Gap += gaps.Add; var stops = new List<(double, float)>();
        int piece = Rate / 5, next = 0, played = 0; double first = -1; var o = new float[Tick]; float last = 0; bool wasPlaying = false;
        for (double now = 0; now < 120; now += Tick / (double)Rate)
        {
            while (next < arrivals.Count && arrivals[next] <= now) { var from = next * piece; var len = Math.Min(piece, audio.Length - from); if (len > 0) s.Push(audio.AsSpan(from, len), now); next++; if (end && next == arrivals.Count) s.End(); }
            var n = s.Pull(o, now);
            if (n > 0) { if (first < 0) first = now; played += n; last = o[n - 1]; wasPlaying = true; }
            else if (wasPlaying && played < audio.Length) { stops.Add((now, last)); wasPlaying = false; }
            if (played >= audio.Length) break;
        }
        return (gaps, stops, played, first);
    }

    /// <summary>100 pieces of 0.2 s in bursts of five, the way a voice model sends a second of speech at a time. A burst comes every
    /// <paramref name="every"/> seconds on average, up to <paramref name="spread"/> earlier or later, so the speech runs ahead and falls behind.</summary>
    static List<double> Bursts(int seed = 7, double every = .95, double spread = .4) { var rnd = new Random(seed); var at = new List<double>(); double t = .3; for (int i = 0; i < 100; i++) { if (i % 5 == 0) t += every - spread + rnd.NextDouble() * spread * 2; at.Add(t + i % 5 * .01); } return at; }
    /// <summary>How often the old speaker, which played each piece the moment it came, would have run dry.</summary>
    static int Breaks(List<double> at) { double until = 0; int n = 0; foreach (var a in at) { if (a > until + .001 && until > 0) n++; until = Math.Max(until, a) + .2; } return n; }

    /// <summary>A whole conversation through one smoother: answers one after another, each a separate reply.</summary>
    static (List<double> Gaps, List<double> FirstSounds) Session(int seed, double every, double spread, double head, int answers = 8)
    {
        var s = new Smoother(Rate, () => Math.Max(2.5, head * 2)) { First = head }; var gaps = new List<double>(); s.Gap += gaps.Add; var firsts = new List<double>(); var o = new float[Tick]; double now = 0;
        for (int a = 0; a < answers; a++)
        {
            var audio = Speech(12); var at = Bursts(seed * 100 + a, every, spread).Take(60).Select(x => x + now).ToList(); int next = 0, played = 0; double first = -1;
            for (; played < audio.Length && now < 10_000; now += Tick / (double)Rate)
            {
                while (next < at.Count && at[next] <= now) { var f = next * Rate / 5; s.Push(audio.AsSpan(f, Math.Min(Rate / 5, audio.Length - f)), at[next]); next++; if (next == at.Count) s.End(); }
                var n = s.Pull(o, now); if (n > 0 && first < 0) first = now - at[0] + .3; played += n;
            }
            firsts.Add(first); now += 3;
        }
        return (gaps, firsts);
    }

    /// <summary>Pauses per answer over six conversations of eight answers each, and how many the old speaker would have had.</summary>
    static (double Before, double Now, double Longest) Measure(double every, double spread, double head = 1.2)
    {
        int old = 0, n = 0, total = 0; double worst = 0;
        for (int seed = 1; seed <= 6; seed++) { var r = Session(seed, every, spread, head); for (int a = 0; a < 8; a++) old += Breaks(Bursts(seed * 100 + a, every, spread).Take(60).ToList()); n += r.Gaps.Count; worst = Math.Max(worst, r.Gaps.DefaultIfEmpty(0).Max()); total += 8; }
        return (old / (double)total, n / (double)total, worst);
    }

    [Fact]
    public void On_a_steady_connection_answers_are_heard_without_breaks()
    {
        // Speech sent a little faster than it is spoken, in bursts that come up to 0.4 s early or late.
        var (before, now, _) = Measure(.95, .4);
        Assert.True(before > 1, $"the old speaker broke {before:0.0} times per answer: the test proves nothing");
        Assert.True(now <= .05, $"{now:0.00} pauses per answer");
    }

    [Fact]
    public void On_a_rough_connection_the_few_pauses_left_are_short()
    {
        // Speech sent only as fast as it is spoken, with bursts up to 0.6 s early or late.
        var (before, now, longest) = Measure(1.0, .6);
        Assert.True(now < before / 4, $"{now:0.00} pauses per answer against {before:0.0} before");
        Assert.True(longest < 800, $"the longest pause was {longest:0} ms");
    }

    [Fact]
    public void When_the_connection_stalls_the_pause_falls_between_words()
    {
        var audio = Speech(8); var at = new List<double>();
        for (int i = 0; i < 40; i++) at.Add(.2 + i * .1 + (i >= 15 ? 3 : 0)); // after 3 s of speech the line goes quiet for 3 s
        var s = Run(audio, at);
        Assert.Single(s.Gaps);
        Assert.True(Math.Abs(s.Stops[0].Last) < .02f, $"stopped on a sample of {s.Stops[0].Last}, which is mid-word");
        Assert.Equal(audio.Length, s.Played);
    }

    [Fact]
    public void A_short_reply_marked_finished_plays_at_once()
    {
        var yes = Speech(.4); var s = new Smoother(Rate, () => 2.5); s.Push(yes, 0); s.End();
        Assert.Equal(Tick, s.Pull(new float[Tick], 0));
    }

    [Fact]
    public void A_reply_that_never_says_it_has_ended_still_plays_and_finishes()
    {
        var r = Run(Speech(1), [.1, .2, .3, .4, .5], end: false);
        Assert.Equal(Rate, r.Played);
    }

    [Fact]
    public void Cutting_leaves_only_a_short_fade()
    {
        var s = new Smoother(Rate, () => 2.5); s.Push(Speech(3), 0); s.End(); s.Pull(new float[Tick], 0); s.Cut();
        Assert.True(s.Count <= Rate / 100); Assert.True(s.Ended);
    }

    [Fact]
    public void The_buffer_never_grows_past_what_the_owner_allowed()
    {
        var audio = Speech(10); var at = new List<double>(); for (int i = 0; i < 50; i++) at.Add(.2 + i * .25 + (i % 10 == 9 ? 2 : 0));
        var s = new Smoother(Rate, () => 1.2); var o = new float[Tick]; int next = 0; double most = 0;
        for (double now = 0; now < 60 && (next < at.Count || s.Count > 0); now += .01) { while (next < at.Count && at[next] <= now) { var f = next * Rate / 5; s.Push(audio.AsSpan(f, Math.Min(Rate / 5, audio.Length - f)), now); next++; if (next == at.Count) s.End(); } s.Pull(o, now); most = Math.Max(most, s.Target); }
        Assert.True(most <= 1.2 + 1e-9, $"grew to {most}");
    }
}
