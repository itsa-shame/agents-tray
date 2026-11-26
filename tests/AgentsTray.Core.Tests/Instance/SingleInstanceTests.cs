using System.Collections.Concurrent;
using AgentsTray.Core.Instance;

namespace AgentsTray.Core.Tests.Instance;

public class SingleInstanceTests
{
    [Fact]
    public void The_second_start_is_refused_and_can_signal_the_first()
    {
        using var dir = new TempDir();
        var received = new BlockingCollection<InstanceMessage>();

        using (var first = SingleInstance.TryAcquire(dir.Path, received.Add))
        {
            Assert.NotNull(first);
            Assert.Null(SingleInstance.TryAcquire(dir.Path, _ => { }));

            Assert.True(SingleInstance.Signal(dir.Path, InstanceMessage.Show));
            Assert.True(received.TryTake(out var show, TimeSpan.FromSeconds(5)));
            Assert.Equal(InstanceMessage.Show, show);

            Assert.True(SingleInstance.Signal(dir.Path, InstanceMessage.Exit));
            Assert.True(received.TryTake(out var exit, TimeSpan.FromSeconds(5)));
            Assert.Equal(InstanceMessage.Exit, exit);
        }

        // Released: nobody answers, and a new instance may start.
        Assert.False(SingleInstance.Signal(dir.Path, InstanceMessage.Show));
        using var again = SingleInstance.TryAcquire(dir.Path, _ => { });
        Assert.NotNull(again);
    }

    [Fact]
    public void Only_known_messages_are_understood()
    {
        Assert.Equal(InstanceMessage.Show, SingleInstance.Decode("show\n"));
        Assert.Equal(InstanceMessage.Exit, SingleInstance.Decode(" exit "));
        Assert.Null(SingleInstance.Decode("rm -rf"));
        Assert.Equal("exit", SingleInstance.Encode(InstanceMessage.Exit));
    }
}
