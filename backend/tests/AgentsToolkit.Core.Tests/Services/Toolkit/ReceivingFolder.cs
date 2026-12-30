using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Tests.Services.Toolkit;

/// <summary>A scratch folder that takes part as a server's does: it is given entries and gives none.</summary>
internal sealed class ReceivingFolder(IToolkitFolder folder) : IToolkitFolder
{
    public string Id => folder.Id;

    /// <summary>The entries it may have, by key.</summary>
    public HashSet<string> Given { get; } = [];

    public FolderSnapshot Read()
    {
        return folder.Read() with { ReceivesOnly = true, Allowed = key => Given.Contains(key.ToString()) };
    }

    public IReadOnlyList<ApplyOutcome> Apply(FolderActions actions, string backupLabel)
    {
        return folder.Apply(actions, backupLabel);
    }

    public IReadOnlyList<EntryNotes> Check(IReadOnlyList<ToolkitItem> items)
    {
        return folder.Check(items);
    }
}
