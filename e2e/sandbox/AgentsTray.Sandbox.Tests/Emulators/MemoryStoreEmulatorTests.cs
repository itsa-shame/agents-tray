using AgentsTray.Core.Services.Memory.Store;
using AgentsTray.Sandbox.Emulators.Tools;

namespace AgentsTray.Sandbox.Tests.Emulators;

/// <summary>The stand-in's files as the tray's own code reads them: its configuration and its pinned version.</summary>
public class MemoryStoreEmulatorTests
{
    [Fact]
    public void The_stand_ins_configuration_is_one_the_tray_reads_and_keeps_as_its_own()
    {
        var text = MemoryStoreEmulator.ConfigText();

        Assert.Equal(MemoryStoreEmulator.DefaultPort, MemoryConfigFile.Port(text));
        var kept = MemoryConfigFile.With(text, 50123);
        Assert.Equal(50123, MemoryConfigFile.Port(kept));
        Assert.Contains("embedding_provider = \"none\"", kept);
        Assert.Contains("backfill_on_start = false", kept);
        Assert.True(kept.IndexOf("backfill_on_start = false", StringComparison.Ordinal) <
                    kept.IndexOf("[auth]", StringComparison.Ordinal));
        Assert.Contains("bearer_token_file = \"auth-tokens/default\"", kept);
    }

    [Fact]
    public void The_stand_in_plays_the_version_the_tray_pins()
    {
        Assert.Equal(MemoryRelease.Version, MemoryStoreEmulator.Version);
    }
}
