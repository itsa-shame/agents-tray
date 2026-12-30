using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Launch;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Backend.Tests.Machines;

/// <summary>The launch service of a test: every launch on a server kept, answered as <see cref="Answer" /> says; nothing else is asked.</summary>
internal sealed class RecordingLaunches : ILaunchService
{
    public List<(LaunchRequest Request, ServerRun Server)> OnServer { get; } = [];

    /// <summary>What a launch on a server answers; null = started with its launch's id.</summary>
    public LaunchOutcome? Answer { get; set; }

    public event Action<CommandResult>? ScriptFailed
    {
        add { }
        remove { }
    }

    public event Action<HelperSilence>? HelperSilent
    {
        add { }
        remove { }
    }

    public LaunchOutcome LaunchOnServer(LaunchRequest request, ServerRun server)
    {
        OnServer.Add((request, server));
        return Answer ?? new LaunchOutcome.Started(server.LaunchId);
    }

    public Task<bool> FocusInIdeAsync(string launchId) => Task.FromResult(false);

    public Task<bool> CloseInIdeAsync(string launchId) => Task.FromResult(false);

    public void CloseTerminalWhenDone(string tty)
    {
    }

    public LaunchOutcome Launch(LaunchRequest request) => throw NotAsked();
    public LaunchOutcome Install(AgentKind agent, InstallMethod method) => throw NotAsked();
    public LaunchOutcome Switch(AgentInstall install, string version) => throw NotAsked();
    public LaunchOutcome Uninstall(AgentInstall install) => throw NotAsked();

    public LaunchOutcome OpenCommand(string what, AgentKind agent, ProcessStartSpec command,
        string? subscriptionKey = null) => throw NotAsked();

    public LaunchOutcome OpenFolder(string folder) => throw NotAsked();
    public string AutomaticTerminal() => throw NotAsked();
    public LaunchAppsSnapshot Apps(bool fresh) => throw NotAsked();
    public HelperInstallOutcome InstallHelper(string appId) => throw NotAsked();

    private static InvalidOperationException NotAsked() => new("Not asked in these tests.");
}
