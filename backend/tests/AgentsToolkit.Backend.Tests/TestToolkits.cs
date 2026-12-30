using AgentsToolkit.Backend.Toolkit;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Toolkit;
using AgentsToolkit.Core.Services.Toolkit.Files;
using AgentsToolkit.Core.Services.Toolkit.Local;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests;

/// <summary>A toolkit host for the tests that only need one to be there.</summary>
internal static class TestToolkits
{
    /// <summary>One whose toolkit holds nothing, over agents' folders that do not exist under <paramref name="root" />.</summary>
    public static ToolkitHost Empty(AppState state, string root)
    {
        var agents = AgentsService.For(AgentMachine.Current(), ClaudePaths.Resolve(null, root),
            new CodexPaths(Path.Combine(root, ".codex")), AntigravityPaths.For(root));
        var sync = new ToolkitSync(new ToolkitFiles(state.Paths.ToolkitDir), TimeProvider.System,
            NullLogger<ToolkitSync>.Instance);
        return new ToolkitHost(state, new SettingsService(state, NullLogger<SettingsService>.Instance),
            new ToolkitFolders(state, agents, HostOs.Windows), sync, TimeProvider.System, NullLogger<ToolkitHost>.Instance);
    }
}
