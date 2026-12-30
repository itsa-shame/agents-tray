using System.Runtime.InteropServices;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Memory.Client;
using AgentsToolkit.Core.Services.Memory.Store;

namespace AgentsToolkit.Core.Tests.Services.Memory.Client;

/// <summary>A server's link to another computer's store: the address and the machine's key in its data folder.</summary>
public sealed class MemoryClientLinkTests
{
    private const string Key = "aim_0000000000000000";

    private static MemoryFiles Files(TempDir temp)
    {
        return new MemoryFiles(temp.Combine("memory"), MemoryRelease.For(HostOs.Linux, Architecture.X64)!);
    }

    [Fact]
    public void A_machine_without_the_files_is_not_connected()
    {
        using var temp = new TempDir();

        Assert.Null(MemoryClientLink.Port(Files(temp)));
    }

    [Fact]
    public void The_link_is_the_address_and_the_key_in_the_files_the_store_s_program_reads()
    {
        using var temp = new TempDir();
        var files = Files(temp);

        MemoryClientLink.Write(files, 24680, Key);

        Assert.Equal("server_url = \"http://127.0.0.1:24680\"\n", File.ReadAllText(files.ConfigFile));
        Assert.Equal(Key, File.ReadAllText(Path.Combine(files.DataDir, "auth-token")));
        Assert.Equal("Authorization: Bearer " + Key, File.ReadAllText(Path.Combine(files.DataDir, "auth-header")));
        Assert.Equal(24680, MemoryClientLink.Port(files));
        if (!OperatingSystem.IsWindows())
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite,
                File.GetUnixFileMode(Path.Combine(files.DataDir, "auth-token")));
    }

    [Fact]
    public void A_new_link_replaces_the_old_one_and_a_removed_one_leaves_what_the_hooks_queued()
    {
        using var temp = new TempDir();
        var files = Files(temp);
        MemoryClientLink.Write(files, 24680, Key);
        var queued = temp.Write(Path.Combine("memory", "data", "hook-spool", "1.json"), "{}");

        MemoryClientLink.Write(files, 24999, Key + "1");
        Assert.Equal(24999, MemoryClientLink.Port(files));
        Assert.Equal(Key + "1", File.ReadAllText(Path.Combine(files.DataDir, "auth-token")));

        MemoryClientLink.Remove(files);

        Assert.Null(MemoryClientLink.Port(files));
        Assert.False(File.Exists(Path.Combine(files.DataDir, "auth-token")));
        Assert.False(File.Exists(Path.Combine(files.DataDir, "auth-header")));
        Assert.True(File.Exists(queued));
    }

    [Fact]
    public void An_address_without_the_key_is_no_link()
    {
        using var temp = new TempDir();
        var files = Files(temp);
        MemoryClientLink.Write(files, 24680, Key);
        File.Delete(Path.Combine(files.DataDir, "auth-token"));

        Assert.Null(MemoryClientLink.Port(files));
    }
}
