using System.Runtime.InteropServices;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.Memory;
using AgentsToolkit.Core.Services.Memory.Client;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.MachineHost.Local;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Memory;

/// <summary>
///     A server's part of the shared memory on scratch folders: the link's files, the routes in its home folder and the
///     entries of its subscriptions, which follow the link.
/// </summary>
public sealed class LocalMachineMemoryTests : IDisposable
{
    private const string Key = "aim_0000000000000000";
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private readonly string _root = Path.Combine(Path.GetTempPath(), "att-" + Guid.NewGuid().ToString("N")[..12]);

    private string Home => Path.Combine(_root, "home");

    private string CodexConfig => Path.Combine(Home, ".codex", "config.toml");

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    /// <summary>A Linux server with Codex's own folder, and the store's build unpacked or not.</summary>
    private (LocalMachineMemory Memory, MemoryFiles Files) Server(bool installed = true)
    {
        var paths = new AppPaths(Path.Combine(_root, "data"));
        var state = new AppState(paths, AppConfig.Defaults(Home), AccountsState.Initial(Now), new UnsavedSettingsStore());
        var claude = new ClaudePaths(Path.Combine(Home, ".claude")) { GlobalConfigFile = Path.Combine(Home, ".claude.json") };
        var agents = AgentsService.For(AgentMachine.Current(), claude, new CodexPaths(Path.Combine(Home, ".codex")),
            new AntigravityPaths(Path.Combine(Home, ".gemini")));
        Directory.CreateDirectory(Path.Combine(Home, ".codex"));
        var files = new MemoryFiles(paths.MemoryDir, MemoryRelease.For(HostOs.Linux, RuntimeInformation.OSArchitecture)!);
        if (installed)
        {
            Directory.CreateDirectory(files.InstallDir);
            File.WriteAllText(files.Executable, "the store");
            File.WriteAllText(files.Marker, files.Archive.Sha256 + "\n");
        }

        var connections = new MemoryConnections(state, agents, files, HostOs.Linux,
            NullLogger<MemoryConnections>.Instance, () => MemoryClientLink.Port(files) is not null);
        var options = new LocalMachineOptions(HostOs.Linux, "/home/agents-toolkit/agents-toolkit-cli") { MemoryClient = true };
        return (new LocalMachineMemory(options, state, connections, Home, NullLogger<LocalMachineMemory>.Instance), files);
    }

    [Fact]
    public async Task The_computer_that_runs_the_store_has_no_such_part()
    {
        var state = new AppState(new AppPaths(Path.Combine(_root, "data")), AppConfig.Defaults(Home),
            AccountsState.Initial(Now), new UnsavedSettingsStore());
        var memory = new LocalMachineMemory(new LocalMachineOptions(HostOs.Windows, "agents-toolkit-cli"), state, null, Home,
            NullLogger<LocalMachineMemory>.Instance);

        Assert.Equal(MachineMemory.None, await memory.StateAsync(CancellationToken.None));
        var refused = await Assert.ThrowsAsync<BackendException>(() =>
            memory.ConnectAsync(24680, Key, [], CancellationToken.None));
        Assert.Equal(BackendErrorCode.Unsupported, refused.Code);
        Assert.False(Directory.Exists(Path.Combine(_root, "data", "memory")));
    }

    [Fact]
    public async Task A_server_says_which_archive_it_needs_before_it_has_the_build()
    {
        var (memory, files) = Server(false);

        var state = await memory.StateAsync(CancellationToken.None);

        Assert.Null(state.Version);
        Assert.False(state.Connected);
        Assert.False(state.Reachable);
        Assert.Equal(files.Archive.FileName, state.Archive);
        Assert.StartsWith("ai-memory-linux-", state.Archive);
    }

    [Fact]
    public async Task A_link_writes_the_key_the_routes_and_the_entries_and_is_removed_with_them()
    {
        var (memory, files) = Server();
        MemoryRoute[] routes = [new("/home/agents-toolkit/projects/site-0a1b2c3d", "acme-site")];

        var connected = await memory.ConnectAsync(24680, Key, routes, CancellationToken.None);

        Assert.Equal(MemoryRelease.Version, connected.Version);
        Assert.True(connected.Connected);
        // Nothing listens on that port here.
        Assert.False(connected.Reachable);
        Assert.Equal(24680, MemoryClientLink.Port(files));
        Assert.Equal(Key, File.ReadAllText(Path.Combine(files.DataDir, "auth-token")));
        Assert.Contains("route_project = \"acme-site\"", File.ReadAllText(Path.Combine(Home, MemoryRoutesFile.Name)));
        var config = File.ReadAllText(CodexConfig);
        Assert.Contains("[mcp_servers.ai-memory]", config);
        Assert.Contains(files.DataDir, config);
        Assert.DoesNotContain(Key, config);

        var moved = await memory.ConnectAsync(24999, null, [], CancellationToken.None);

        Assert.True(moved.Connected);
        Assert.Equal(24999, MemoryClientLink.Port(files));
        Assert.Equal(Key, File.ReadAllText(Path.Combine(files.DataDir, "auth-token")));
        Assert.False(File.Exists(Path.Combine(Home, MemoryRoutesFile.Name)));

        await memory.SetRoutesAsync(routes, CancellationToken.None);
        Assert.True(File.Exists(Path.Combine(Home, MemoryRoutesFile.Name)));

        var gone = await memory.DisconnectAsync(CancellationToken.None);

        Assert.False(gone.Connected);
        Assert.Equal(MemoryRelease.Version, gone.Version);
        Assert.Null(MemoryClientLink.Port(files));
        Assert.False(File.Exists(Path.Combine(Home, MemoryRoutesFile.Name)));
        Assert.DoesNotContain("ai-memory", File.ReadAllText(CodexConfig));
    }

    [Fact]
    public async Task A_port_alone_needs_a_key_that_is_there()
    {
        var (memory, files) = Server();

        var refused = await Assert.ThrowsAsync<BackendException>(() =>
            memory.ConnectAsync(24680, null, [], CancellationToken.None));

        Assert.Equal(BackendErrorCode.InvalidArgument, refused.Code);
        Assert.Null(MemoryClientLink.Port(files));
        await Assert.ThrowsAsync<BackendException>(() => memory.ConnectAsync(0, Key, [], CancellationToken.None));
    }
}
