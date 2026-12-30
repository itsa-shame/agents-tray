using AgentsToolkit.Backend.Folders;
using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Launch;

/// <summary>
///     An agent started on a server, and a terminal attached again to one (docs/remote-agents/PLAN.md, Launching): the
///     folder's mapping found (none: the launch answers its review, <see cref="LaunchOutcome.FolderNotMapped" />) and its
///     first pass and first history exchange waited for (<see cref="IFolderSync" />), a pass for the launch written, then the subscription's launch method here opened with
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
    ILogger<ServerLaunches> logger,
    ServerAccessDesk? desk = null)
{
    /// <summary>What a cancelled launch's call ends with (<c>launch.cancel</c>); the client that cancelled it shows nothing.</summary>
    public const string CancelledMessage = "The launch was cancelled.";

    /// <summary>A new agent (or a resume) of a server's subscription, in a folder of this computer.</summary>
    /// <param name="cancel">
    ///     The client gave the launch up (<c>launch.cancel</c>): the wait for the folder's first copy ends, and a mapping
    ///     whose first copy had not ended goes with it (<see cref="IFolderSync.DropUnfinishedAsync" />).
    /// </param>
    /// <exception cref="BackendException">
    ///     <see cref="BackendErrorCode.MachineUnavailable" />: the server is not connected or did not answer; the server's own
    ///     refusal of the folder; <see cref="BackendErrorCode.Failed" /> with <see cref="CancelledMessage" />: cancelled.
    /// </exception>
    public async Task<LaunchOutcome> LaunchAsync(LaunchRequest request, CancellationToken cancel = default)
    {
        var place = await PlaceAsync(request, cancel).ConfigureAwait(false);
        if (place.Refusal is { } refusal) return refusal;

        var (machine, launch) = (request.MachineId!, IdeLaunchPasses.NewId());
        if (desk?.Offer(machine) is { } offer)
        {
            if (request.Access is not { } answer) return new LaunchOutcome.AccessNotGiven(offer);

            await desk.GiveAsync(machine, launch, answer).ConfigureAwait(false);
        }

        var outcome = Open(place.Request, new ServerRun(machine, launch, place.ServerFolder));
        if (outcome is not LaunchOutcome.Started) desk?.TakeBack(machine, launch);
        return outcome;
    }

    /// <summary>
    ///     A session on a server for an agent here (docs/open-session/PLAN.md, step 8): the server's part makes it in the
    ///     folder's copy and types the prompt; a terminal here attaches at once, since the agent may ask something first. A
    ///     terminal that does not open leaves the session on the card, detached. Nobody is asked what the server may have,
    ///     and it gets nothing new (docs/server-access/PLAN.md, decision 3).
    /// </summary>
    /// <param name="send">Send the prompt once it stands in the input.</param>
    /// <exception cref="BackendException">As for <see cref="LaunchAsync" />, or the server refuses the prompt.</exception>
    public async Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt, bool send)
    {
        var place = await PlaceAsync(request, CancellationToken.None).ConfigureAwait(false);
        if (place.Refusal is { } refusal) return new OpenedSession(refusal);

        var server = router.Server(request.MachineId!).Launches;
        var opened = await server.OpenSessionAsync(place.Request with { Folder = place.ServerFolder }, prompt, send)
            .ConfigureAwait(false);
        if (opened is not { Launch: LaunchOutcome.Started, Ticket: { } ticket }) return opened;

        var shown = Open(place.Request, new ServerRun(request.MachineId!, ticket, null));
        if (shown is not LaunchOutcome.Started)
            logger.LogWarning("open session: no terminal here for {Launch} on {Machine} ({Outcome}); it stays detached",
                ticket, request.MachineId, shown.GetType().Name);
        return new OpenedSession(shown is LaunchOutcome.Started ? shown : opened.Launch,
            await server.PromptAsync(ticket).ConfigureAwait(false), opened.PromptFile);
    }

    /// <summary>An agent run without a terminal on a server, in the folder's copy there.</summary>
    /// <exception cref="BackendException">As for <see cref="LaunchAsync" />; the folder has no copy, or the server refuses the run.</exception>
    public async Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt)
    {
        var place = await PlaceAsync(request, CancellationToken.None).ConfigureAwait(false);
        if (place.Refusal is { } refusal) throw new BackendException(BackendErrorCode.Failed, Reason(refusal));

        // The caller's process is this computer's: the server cannot look it up, and no run there started it.
        return await router.Server(request.MachineId!).Launches
            .RunHeadlessAsync(place.Request with { Folder = place.ServerFolder }, prompt, 0).ConfigureAwait(false);
    }

    private static string Reason(LaunchOutcome refusal)
    {
        return refusal switch
        {
            LaunchOutcome.FolderMissing missing => $"The folder {missing.Folder} does not exist.",
            LaunchOutcome.AgentNotFound agent => $"{agent.Command} is not installed on the server.",
            LaunchOutcome.FolderNotMapped => NoCopy,
            _ => "The server cannot run it."
        };
    }

    /// <summary>What an agent is told of a folder no user has let the tray copy yet.</summary>
    private const string NoCopy =
        "The folder has no copy on that server yet. Ask the user to start an agent there in this folder once from the tray, which copies it.";

    /// <summary>The request with its folder and configuration settled and the folder's copy, or why it cannot start.</summary>
    private sealed record Place(LaunchRequest Request, string ServerFolder, LaunchOutcome? Refusal = null);

    private async Task<Place> PlaceAsync(LaunchRequest request, CancellationToken cancel)
    {
        var machine = request.MachineId!;
        router.Connected(machine);
        var folder = LocalFolder(request.Folder);
        if (!Directory.Exists(folder)) return new Place(request, "", new LaunchOutcome.FolderMissing(request.Folder));

        if (links.Find(machine)?.Data.Scan is { } scan && !scan.Installed.Contains(request.Agent))
            return new Place(request, "", new LaunchOutcome.AgentNotFound(request.Agent, AgentKinds.Code(request.Agent)));

        FolderMapping? mapping;
        try
        {
            mapping = await folders.ReadyAsync(machine, folder, cancel).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            var dropped = await folders.DropUnfinishedAsync(machine, folder).ConfigureAwait(false);
            logger.LogInformation("launch: cancelled while {Folder} was copied to {Machine}{Dropped}", folder, machine,
                dropped ? "; its unfinished copy's mapping went" : "");
            throw new BackendException(BackendErrorCode.Failed, CancelledMessage);
        }

        if (cancel.IsCancellationRequested) throw new BackendException(BackendErrorCode.Failed, CancelledMessage);
        if (mapping is null)
            return new Place(request, "", new LaunchOutcome.FolderNotMapped(await folders
                .ReviewAsync(machine, folder, CancellationToken.None).ConfigureAwait(false)));

        var configId = request.ConfigId ?? links.Find(machine)?.Data.Settings?.LaunchConfigs.For(request.Agent)
            .ForSubscription(request.AccountId)?.Id;
        return new Place(request with { Folder = folder, ConfigId = configId }, mapping.ServerFolder);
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

    /// <summary>A folder as mappings key it: a full path without a separator at its end.</summary>
    private static string LocalFolder(string folder)
    {
        var trimmed = Path.TrimEndingDirectorySeparator(folder);
        return trimmed.Length == 0 ? folder : trimmed;
    }
}
