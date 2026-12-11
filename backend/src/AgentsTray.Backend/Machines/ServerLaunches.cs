using AgentsTray.Backend.Launch;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch;
using AgentsTray.Core.Services.Launch.Ide;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Backend.Machines;

/// <summary>
///     An agent started on a server, and a terminal attached again to one (docs/remote-agents/PLAN.md, Launching): the
///     folder's copy there found or made (its <see cref="FolderMapping" />), its first pass waited for
///     (<see cref="IFolderSync" />), a pass for the launch written, then the subscription's launch method here opened with
///     the local runner (<c>run --machine &lt;id&gt; --launch &lt;id&gt;</c>), which attaches to the launch's tmux
///     session there. The launch is watched like any other: it settles when its runner attaches.
/// </summary>
internal sealed class ServerLaunches(
    MachineRouter router,
    MachineLinks links,
    AppState state,
    ILaunchService launches,
    IdeLaunchPasses passes,
    LaunchWatch watch,
    IFolderSync folders,
    HostOs os,
    ILogger<ServerLaunches> logger)
{
    /// <summary>A new agent (or a resume) of a server's subscription, in a folder of this computer.</summary>
    /// <exception cref="BackendException">
    ///     <see cref="BackendErrorCode.MachineUnavailable" />: the server is not connected or did not answer; the server's own
    ///     refusal of the folder.
    /// </exception>
    public async Task<LaunchOutcome> LaunchAsync(LaunchRequest request)
    {
        var machine = request.MachineId!;
        var link = router.Connected(machine);
        var folder = LocalFolder(request.Folder);
        if (!Directory.Exists(folder)) return new LaunchOutcome.FolderMissing(request.Folder);

        if (links.Find(machine)?.Data.Scan is { } scan && !scan.Installed.Contains(request.Agent))
            return new LaunchOutcome.AgentNotFound(request.Agent, AgentKinds.Code(request.Agent));

        var mapping = await MappingAsync(link, machine, folder).ConfigureAwait(false);
        await folders.WaitForFirstPassAsync(mapping, CancellationToken.None).ConfigureAwait(false);
        var configId = request.ConfigId ?? links.Find(machine)?.Data.Settings?.LaunchConfigs.For(request.Agent)
            .ForSubscription(request.AccountId)?.Id;
        var launch = request with { Folder = folder, ConfigId = configId };
        return Open(launch, new ServerRun(machine, IdeLaunchPasses.NewId(), mapping.ServerFolder));
    }

    /// <summary>
    ///     A terminal attached again to the server's session of <paramref name="pid" />: one of the tray's tmux sessions
    ///     there (it has a launch), in its folder here (the mapping's, else the home folder).
    /// </summary>
    /// <exception cref="BackendException">
    ///     <see cref="BackendErrorCode.MachineUnavailable" />: the server is not connected;
    ///     <see cref="BackendErrorCode.InvalidArgument" />: no such session there, or one the tray did not start.
    /// </exception>
    public LaunchOutcome Attach(string machineId, int pid)
    {
        router.Connected(machineId);
        var session = SessionOf(machineId, pid)
                      ?? throw new BackendException(BackendErrorCode.InvalidArgument,
                          $"No session with process {pid} runs on the server.");
        if (session.Launch is not { } launchId)
            throw new BackendException(BackendErrorCode.InvalidArgument,
                "The session was not started by the tray, so there is no terminal to attach to it.");

        var mapping = state.Config.FolderMappings.Of(machineId)
            .FirstOrDefault(item => item.ServerFolder == session.Cwd);
        var folder = mapping is not null && Directory.Exists(mapping.LocalFolder) ? mapping.LocalFolder : Host.HomeDirectory();
        var request = new LaunchRequest(folder, session.AccountId, null, session.Agent) { MachineId = machineId };
        return Open(request, new ServerRun(machineId, launchId, null));
    }

    /// <summary>The server's session of <paramref name="pid" /> as its last scan showed it; null when it showed none.</summary>
    public ActiveSession? SessionOf(string machineId, int pid)
    {
        return links.Find(machineId)?.Data.Scan?.Sessions.FirstOrDefault(session => session.Pid == pid);
    }

    /// <summary>The pass, the launch method's terminal or IDE, the watch; the pass taken back when nothing opened.</summary>
    private LaunchOutcome Open(LaunchRequest request, ServerRun server)
    {
        try
        {
            passes.WritePass(server.LaunchId, DateTimeOffset.UtcNow);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogError(error, "launch: no pass for launch {Launch}", server.LaunchId);
            return new LaunchOutcome.Failed(error.Message);
        }

        var outcome = launches.LaunchOnServer(request, server);
        if (outcome is not LaunchOutcome.Started)
        {
            passes.DropPass(server.LaunchId);
            return outcome;
        }

        return new LaunchOutcome.Started(watch.Watch(request, server.LaunchId));
    }

    /// <summary>
    ///     The folder's mapping to that server: the stored one, else a new one, saved; either way its copy there is made
    ///     when missing (the server answers its full path).
    /// </summary>
    private async Task<FolderMapping> MappingAsync(ServerLink link, string machine, string folder)
    {
        var stored = state.Config.FolderMappings.Find(new FolderMappingKey(machine, folder));
        var name = stored is not null && ServerFolders.IsName(Path.GetFileName(stored.ServerFolder))
            ? Path.GetFileName(stored.ServerFolder)
            : ServerFolders.NameFor(folder, os != HostOs.Linux);
        var serverFolder = await MachineRouter.OnServerAsync(link,
            (backend, _) => backend.Launch.PrepareFolderAsync(name), MachineRouter.CallTimeout).ConfigureAwait(false);
        if (stored is not null && stored.ServerFolder == serverFolder) return stored;

        var mapping = (stored ?? new FolderMapping(machine, folder, serverFolder)) with { ServerFolder = serverFolder };
        try
        {
            var config = state.Config;
            state.UpdateConfig(config with { FolderMappings = config.FolderMappings.With(mapping) });
            logger.LogInformation("launch: {Folder} is {ServerFolder} on server {Machine}", folder, serverFolder, machine);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // The agent still starts there; the next launch finds the same copy by its name.
            logger.LogError(error, "launch: the mapping of {Folder} to server {Machine} was not saved", folder, machine);
        }

        return mapping;
    }

    /// <summary>A folder as mappings key it: a full path without a separator at its end.</summary>
    private static string LocalFolder(string folder)
    {
        var trimmed = Path.TrimEndingDirectorySeparator(folder);
        return trimmed.Length == 0 ? folder : trimmed;
    }
}
