using System.Text.RegularExpressions;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.ServerSetup.Records;
using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.Local;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.MachineHost.Errors;

namespace AgentsToolkit.MachineHost.Local;

/// <summary>
///     This machine's folders in the toolkit of the computer that links it: read and written through the agents' stores
///     with this machine's OS (a Windows program is not written to a Linux server). The computer that keeps the toolkit
///     answers too, but its own toolkit reads its folders without this part. The owner's install id is kept in the
///     toolkit's folder of this machine's data.
/// </summary>
public sealed partial class LocalMachineToolkit(AppState state, IAgentsService agents, ISettingsService settings, HostOs os)
    : IMachineToolkit
{
    private const string OwnerFile = "owner";

    private readonly ToolkitFolders _folders = new(state, agents, os);

    public Task<IReadOnlyList<string>> FoldersAsync(CancellationToken cancel)
    {
        return BackendErrors.OffThread(() => (IReadOnlyList<string>)_folders.Connected()
            .Select(folder => folder.Id[(folder.Id.IndexOf('/') + 1)..])
            .ToList(), cancel);
    }

    public Task<ToolkitSnapshotData> ReadAsync(string accountId, CancellationToken cancel)
    {
        return BackendErrors.OffThread(() => ToolkitWire.Of(Folder(accountId).Read()), cancel);
    }

    public Task<IReadOnlyList<ToolkitOutcomeData>> ApplyAsync(string accountId, IReadOnlyList<ToolkitWriteData> writes,
        IReadOnlyList<string> removes, IReadOnlyList<string> own, string label, CancellationToken cancel)
    {
        return BackendErrors.OffThread(() =>
        {
            if (!Label().IsMatch(label)) throw new ArgumentException($"'{label}' is no pass's label.");

            var actions = new FolderActions(writes.Select(ToolkitWire.Of).ToList(), removes.Select(ToolkitKey.Parse).ToList())
                { Own = own.Select(ToolkitKey.Parse).ToList() };
            return (IReadOnlyList<ToolkitOutcomeData>)Folder(accountId).Apply(actions, label).Select(ToolkitWire.Of).ToList();
        }, cancel);
    }

    public Task<IReadOnlyList<ToolkitNotesData>> CheckAsync(string accountId, IReadOnlyList<ToolkitWriteData> items,
        CancellationToken cancel)
    {
        return BackendErrors.OffThread(() => (IReadOnlyList<ToolkitNotesData>)Folder(accountId)
            .Check(items.Select(ToolkitWire.Of).ToList())
            .Select(ToolkitWire.Of)
            .ToList(), cancel);
    }

    public Task<string> ClaimAsync(string installId, CancellationToken cancel)
    {
        return BackendErrors.OffThread(() =>
        {
            if (!InstallId.IsId(installId)) throw new ArgumentException("That is no install id.");

            var file = Path.Combine(state.Paths.ToolkitDir, OwnerFile);
            var owner = File.Exists(file) ? SharedFile.ReadAllText(file).Trim() : null;
            if (InstallId.IsId(owner)) return owner!;

            SharedFile.WriteAllTextAtomic(file, installId + "\n");
            return installId;
        }, cancel);
    }

    public Task<string?> OwnerAsync(CancellationToken cancel)
    {
        return BackendErrors.OffThread(() =>
        {
            var file = Path.Combine(state.Paths.ToolkitDir, OwnerFile);
            var owner = File.Exists(file) ? SharedFile.ReadAllText(file).Trim() : null;
            return InstallId.IsId(owner) ? owner : null;
        }, cancel);
    }

    public Task SetEnabledAsync(bool enabled, CancellationToken cancel)
    {
        return BackendErrors.Now(() =>
        {
            settings.SetSharedToolkit(enabled);
            // Only the owner's toolkit tells the machine anything: off, it lets the machine go.
            if (!enabled) File.Delete(Path.Combine(state.Paths.ToolkitDir, OwnerFile));
        });
    }

    /// <exception cref="ArgumentException">The machine has no folder of that subscription.</exception>
    private LocalToolkitFolder Folder(string accountId)
    {
        return _folders.Of(accountId)
               ?? throw new ArgumentException($"There is no folder of the subscription '{accountId}' here.");
    }

    [GeneratedRegex(@"^\d{8}-\d{6}$")]
    private static partial Regex Label();
}
