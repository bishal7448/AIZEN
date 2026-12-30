using System.IO.Pipes;
using Aizen.Core.Wire;

namespace Aizen.Tests;

// AIZEN_PIPE is process-wide. Never connect a test to the owner's running core.
[CollectionDefinition("Isolated pipe", DisableParallelization = true)]
public sealed class IsolatedPipeCollection { }

[Collection("Isolated pipe")]
public sealed class PipeTests : IDisposable
{
    readonly string? _original = Environment.GetEnvironmentVariable("AIZEN_PIPE");
    public PipeTests() => Environment.SetEnvironmentVariable("AIZEN_PIPE", "aizen-test-" + Guid.NewGuid().ToString("N"));
    public void Dispose() => Environment.SetEnvironmentVariable("AIZEN_PIPE", _original);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Starts_only_a_missing_core_and_reconnects_after_it_exits(bool running)
    {
        static NamedPipeServerStream Listen() => new(Peer.Name, PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        using var existing = running ? Listen() : null;
        var launched = new TaskCompletionSource<NamedPipeServerStream>(TaskCreationOptions.RunContinuationsAsynchronously);
        int starts = 0;
        var client = new PipeClient();
        var loop = client.Stay(() =>
        {
            Interlocked.Increment(ref starts);
            launched.SetResult(Listen());
        });
        try
        {
            using var first = existing ?? await launched.Task.WaitAsync(TimeSpan.FromSeconds(2));
            await first.WaitForConnectionAsync().WaitAsync(TimeSpan.FromSeconds(3));
            Assert.Equal(running ? 0 : 1, starts);
            launched = new(TaskCreationOptions.RunContinuationsAsynchronously);
            first.Dispose();
            using var replacement = await launched.Task.WaitAsync(TimeSpan.FromSeconds(3));
            await replacement.WaitForConnectionAsync().WaitAsync(TimeSpan.FromSeconds(3));
            Assert.Equal(running ? 1 : 2, starts);
        }
        finally
        {
            client.Dispose();
            await loop.WaitAsync(TimeSpan.FromSeconds(3));
        }
    }
}
