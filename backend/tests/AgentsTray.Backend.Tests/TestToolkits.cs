using AgentsTray.Backend.Toolkit;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Agents.Antigravity;
using AgentsTray.Core.Services.Agents.Claude;
using AgentsTray.Core.Services.Agents.Codex;
using AgentsTray.Core.Services.Agents.Models;
using AgentsTray.Core.Services.Settings;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Core.Services.Toolkit;
using AgentsTray.Core.Services.Toolkit.Files;
using AgentsTray.Core.Services.Toolkit.Local;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Backend.Tests;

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
