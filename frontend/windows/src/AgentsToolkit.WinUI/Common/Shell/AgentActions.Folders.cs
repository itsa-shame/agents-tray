using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Resources;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     Folder mappings (docs/remote-agents/ui.md): a launch on a server in a folder without a copy there asks the review
///     first (the review window), maps the folder with the answers, then launches again; Settings › Machines › Folder
///     sync maps a picked folder the same way, ends a mapping (keeping or deleting the copy), saves its own patterns,
///     resolves a conflict, syncs now; the Mutagen page reads the tool's facts. Failures are told in a dialog, a
///     pattern the backend refuses and unread facts on the page.
/// </summary>
public sealed partial class AgentActions
{
    /// <summary>
    ///     Shows a review in its window and waits for the answers; null when it was cancelled (the shell sets it).
    ///     <c>forLaunch</c>: a launch waits for it ("Copy and start").
    /// </summary>
    public Func<FolderReview, bool, Task<FolderAnswers?>> ReviewFolder { get; set; } =
        (_, _) => Task.FromResult<FolderAnswers?>(null);

    /// <summary>
    ///     Asks what a server may have of this computer's before an agent starts there and waits for the answer; null when
    ///     it was cancelled (the shell sets it).
    /// </summary>
    public Func<ServerAccessOffer, Task<ServerAccessAnswer?>> AskAccess { get; set; } =
        _ => Task.FromResult<ServerAccessAnswer?>(null);

    /// <summary>
    ///     A launch on a server is on its way (its placeholder id until the call returns): the card shows its folder's
    ///     first pass on the tile meanwhile.
    /// </summary>
    public event Action<string, LaunchRequest>? LaunchWaiting;

    /// <summary>A machine's name by its id, as the machines list has it (the shell sets it); the id while unknown.</summary>
    public Func<string?, string> NameOfMachine { get; set; } = id => id ?? "";

    public async Task MapFolderAsync(string machineId)
    {
        if (await PickFolderAsync() is not { } folder) return;

        try
        {
            if (await backend.Folders.MapAsync(machineId, folder, null) is not FolderMapOutcome.Review review) return;

            if (await ReviewFolder(review.Folder, false) is not { } answers) return;

            if (await backend.Folders.MapAsync(machineId, folder, answers) is FolderMapOutcome.Refused refused)
                await InfoAsync(T.ActionError, T.RefusalText(refused.Reason, refused.Detail));
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "folders: could not map {Folder} to {Machine}", folder, machineId);
            await InfoAsync(T.ActionError, error.Message);
        }
    }

    public async Task UnmapAsync(FolderState folder)
    {
        var machine = NameOfMachine(folder.MachineId);
        string? choice;
        using (host.HoldOpen())
        {
            choice = await dialogs.ChooseAsync(host.DialogRoot(), Texts.Fill(T.UnmapTitle, Path.GetFileName(
                    folder.LocalFolder.TrimEnd('\\', '/'))), T.UnmapConfirm, T.Cancel, [T.UnmapKeepCopy, T.UnmapDeleteCopy],
                Texts.Fill(T.UnmapText, machine));
        }

        var delete = choice == T.UnmapDeleteCopy;
        if (!delete && choice != T.UnmapKeepCopy) return;

        await FolderCallAsync(() => backend.Folders.UnmapAsync(folder.MachineId, folder.LocalFolder, delete), folder);
    }

    public async Task<string?> SetIgnoresAsync(FolderState folder, IReadOnlyList<string> ignores)
    {
        try
        {
            await backend.Folders.SetIgnoresAsync(folder.MachineId, folder.LocalFolder, ignores);
            return null;
        }
        catch (BackendException error) when (error.Code == BackendErrorCode.InvalidArgument)
        {
            return Texts.Fill(T.IgnoreInvalid, error.Message);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "folders: could not save the patterns of {Folder}", folder.LocalFolder);
            return $"{T.ActionError}: {error.Message}";
        }
    }

    public Task ResolveAsync(FolderState folder, FolderResolution resolution)
    {
        return FolderCallAsync(() => backend.Folders.ResolveAsync(folder.MachineId, folder.LocalFolder, resolution),
            folder);
    }

    public Task ExchangeAsync(FolderState folder)
    {
        return FolderCallAsync(() => backend.Folders.ExchangeAsync(folder.MachineId, folder.LocalFolder), folder);
    }

    public Task<MutagenInfo> MutagenAsync()
    {
        return backend.Folders.MutagenAsync();
    }

    /// <summary>
    ///     A launch on a server whose folder has no copy there yet (<c>folderNotMapped</c>): the review, then the mapping
    ///     with its answers, then the launch again; null when the review was cancelled (nothing starts, nothing to tell).
    /// </summary>
    private async Task<LaunchOutcome?> MapThenLaunchAsync(LaunchRequest request, FolderReview review)
    {
        if (await ReviewFolder(review, true) is not { } answers) return null;

        // Cancelled while the review was open: no mapping, no launch.
        if (request.CallId is { } call && _cancelledCalls.ContainsKey(call)) return null;

        var mapped = await backend.Folders.MapAsync(review.MachineId, review.LocalFolder, answers);
        if (mapped is FolderMapOutcome.Refused refused)
            return new LaunchOutcome.Failed(Texts.Fill(T.FolderMapRefused, T.RefusalText(refused.Reason, refused.Detail)));

        // Cancelled while the mapping was made: its first copy has just begun, and goes with it (the part copied stays).
        if (request.CallId is { } mappedCall && _cancelledCalls.ContainsKey(mappedCall))
        {
            await backend.Folders.UnmapAsync(review.MachineId, review.LocalFolder, false);
            return null;
        }

        var again = await backend.Launch.LaunchAsync(request);
        return again is LaunchOutcome.FolderNotMapped
            ? new LaunchOutcome.Failed(Texts.Fill(T.FolderMapRefused, review.LocalFolder))
            : again;
    }

    /// <summary>
    ///     A launch on a server the user was not asked about yet (<c>accessNotGiven</c>): the question, then the launch again
    ///     with the answer; null when it was cancelled (nothing starts, nothing to tell).
    /// </summary>
    private async Task<LaunchOutcome?> GiveThenLaunchAsync(LaunchRequest request, ServerAccessOffer offer)
    {
        if (await AskAccess(offer) is not { } answer) return null;

        // Cancelled while the question was open: no launch.
        if (request.CallId is { } call && _cancelledCalls.ContainsKey(call)) return null;

        return await backend.Launch.LaunchAsync(request with { Access = answer });
    }

    private async Task FolderCallAsync(Func<Task> call, FolderState folder)
    {
        try
        {
            await call();
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "folders: a call about {Folder} on {Machine} failed", folder.LocalFolder,
                folder.MachineId);
            await InfoAsync(T.ActionError, error.Message);
        }
    }

    private void TellLaunchWaiting(string placeholder, LaunchRequest request)
    {
        if (!MachineIds.IsLocal(request.MachineId)) LaunchWaiting?.Invoke(placeholder, request);
    }
}
