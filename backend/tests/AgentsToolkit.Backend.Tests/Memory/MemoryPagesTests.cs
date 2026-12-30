using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Memory;

/// <summary>
///     The memory browser's part of a real backend (not a screenshot run's), on a scratch data folder and scratch agent
///     folders: every service it takes is there, and without a running store it refuses.
/// </summary>
public sealed class MemoryPagesTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "att-" + Guid.NewGuid().ToString("N")[..12]);

    public void Dispose()
    {
        if (!Directory.Exists(_root)) return;

        // SQLite's pool keeps the settings database open.
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(_root, true);
    }

    [Fact]
    public async Task A_real_backend_opens_and_refuses_to_browse_a_store_that_does_not_run()
    {
        var home = Path.Combine(_root, "home");
        var claude = new ClaudePaths(Path.Combine(home, ".claude")) { GlobalConfigFile = Path.Combine(home, ".claude.json") };
        var agents = AgentsService.For(AgentMachine.Current(), claude, new CodexPaths(Path.Combine(home, ".codex")),
            new AntigravityPaths(Path.Combine(home, ".gemini")));
        await using var backend = BackendFactory.Open(new BackendOptions(Host.Current, "agents-toolkit-cli")
        {
            DataDir = Path.Combine(_root, "data"), InstanceDir = Path.Combine(_root, "instance"), Agents = agents
        }, NullLoggerFactory.Instance);

        var refused = await Assert.ThrowsAsync<BackendException>(() => backend.Memory.PagesAsync(null));

        Assert.Equal(BackendErrorCode.Failed, refused.Code);
        Assert.Contains("does not run", refused.Message, StringComparison.Ordinal);
    }
}
