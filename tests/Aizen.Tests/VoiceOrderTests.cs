using Aizen.Core.Mind;
using Aizen.Voice;
using Xunit;

namespace Aizen.Tests;

/// <summary>The spoken orders that start, quieten and end a conversation, in the words people really use.</summary>
public class VoiceOrderTests
{
    [Theory]
    [InlineData("Stop listening", "deaf"), InlineData("stop listening.", "deaf"), InlineData("Don't listen", "deaf"), InlineData("sunna band karo", "deaf"), InlineData("सुनना बंद करो", "deaf"), InlineData("turn the mic off", "deaf")]
    [InlineData("Stay in background", "background"), InlineData("stay in the background", "background"), InlineData("Keep running in background", "background"), InlineData("go to the background", "background"), InlineData("background mein raho", "background")]
    [InlineData("Go to sleep", "rest"), InlineData("That's all", "rest"), InlineData("so jao", "rest"), InlineData("बस इतना ही", "rest")]
    [InlineData("Stop", "stop"), InlineData("ruko", "stop"), InlineData("रुको", "stop")]
    public void Each_order_reaches_its_action(string said, string want) => Assert.Equal(want, Router.Read(said)?.Name);

    [Theory, InlineData("What is the background of the Mughal empire?"), InlineData("I was listening to music"), InlineData("Tell me about Isaac Newton")]
    public void Ordinary_sentences_are_not_orders(string said) => Assert.DoesNotContain(Router.Read(said)?.Name, new[] { "deaf", "background", "rest", "stop" });

    [Fact]
    public void Every_order_the_spotter_listens_for_is_spelled_in_its_own_word_pieces()
    {
        foreach (var (name, ways) in Ears.Orders) { Assert.NotEmpty(ways); foreach (var w in ways) Assert.All(w.Split(' '), p => Assert.False(string.IsNullOrWhiteSpace(p), $"{name}: \"{w}\"")); }
        Assert.Contains(Ears.Orders, o => o.Name == "stop"); Assert.Contains(Ears.Orders, o => o.Name == "listening");
    }
}

/// <summary>Which spoken orders were meant: an order that ends what was said counts, one in the middle of a sentence doesn't.</summary>
public class OrderGateTests
{
    static List<string> Run(params (double At, string? Order, bool Hearing)[] steps)
    {
        var g = new OrderGate(); var got = new List<string>();
        foreach (var (at, order, hearing) in steps) { if (order != null && g.Heard(order, at) is { } now) got.Add(now); if (g.Frame(hearing, at) is { } later) got.Add(later); }
        return got;
    }
    [Theory]
    [InlineData(false, false, true, false)] [InlineData(true, false, true, true)] [InlineData(false, true, true, true)] [InlineData(false, false, false, true)]
    public void A_stop_heard_over_the_speakers_waits_for_Gemini(bool echo, bool headphones, bool live, bool acts) => Assert.Equal(acts, Conversation.Trusted(echo, headphones, live));
    [Theory]
    [InlineData(false, true, false)] [InlineData(true, true, true)] [InlineData(false, false, true)] [InlineData(true, false, true)]
    public void A_tour_over_the_speakers_is_told_to_the_end(bool clean, bool touring, bool breaks) => Assert.Equal(breaks, Conversation.Breaks(clean, touring));
    [Fact] public void Stop_counts_at_once() => Assert.Equal(["stop"], Run((1, "stop", true)));
    [Fact] public void Go_to_sleep_counts_when_the_speech_ends() => Assert.Equal(["sleep"], Run((1, "sleep", true), (1.2, null, true), (1.3, null, false)));
    [Fact] public void Background_music_in_a_sentence_is_not_an_order() => Assert.Empty(Run((1, "background", true), (1.5, null, true), (2.3, null, true), (2.6, null, false)));
    [Fact] public void Stop_then_listening_is_stop_listening() => Assert.Equal(["stop", "deaf"], Run((1, "stop", true), (1.5, "listening", true), (1.8, null, false)));
    [Fact] public void Listening_on_its_own_is_nothing() => Assert.Empty(Run((1, "listening", true), (1.3, null, false)));
}
