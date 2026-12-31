using Microsoft.Extensions.Logging.Abstractions;
using Traika.Backend.Toolkit;
using Traika.Core.Platform;
using Traika.Core.Services.Agents;
using Traika.Core.Services.Agents.Antigravity;
using Traika.Core.Services.Agents.Claude;
using Traika.Core.Services.Agents.Codex;
using Traika.Core.Services.Agents.Models;
using Traika.Core.Services.Settings;
using Traika.Core.Services.Settings.State;
using Traika.Core.Services.Toolkit;
using Traika.Core.Services.Toolkit.Files;
using Traika.Core.Services.Toolkit.Local;

namespace Traika.Backend.Tests;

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
