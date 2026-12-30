using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.FolderSync.Git;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Config.Machines;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Folders;

/// <summary>What the folder mappings' workers share: the settings, the servers, Mutagen, the marks, git, the clock.</summary>
internal sealed record FolderContext(
    AppState State,
    MachineRouter Router,
    MachineLinks Links,
    MutagenHost Host,
    FolderMarks Marks,
    AppPaths Paths,
    HostOs Os,
    TimeProvider Time,
    ILogger Logger)
{
    /// <summary>Git for the mappings (with the exchange's ssh when <paramref name="transport" />); null without git here.</summary>
    public GitRunner? Git(bool transport)
    {
        return GitExecutable.Find() is { } git
            ? new GitRunner(git, Path.Combine(Paths.FoldersDir, "no-hooks"), limit => new ProcessCommandRunner(limit),
                transport ? Host.GitEnvironment : new Dictionary<string, string?>())
            : null;
    }

    /// <summary>Where a mapping's paths are moved aside here (<c>&lt;data&gt;/folders/aside/&lt;copy&gt;</c>).</summary>
    public string AsideOf(FolderMapping mapping)
    {
        return Path.Combine(Paths.FoldersDir, "aside", Path.GetFileName(mapping.ServerFolder));
    }

    /// <summary>The stored mapping now; null when it is gone.</summary>
    public FolderMapping? Mapping(FolderMappingKey key)
    {
        return State.Config.FolderMappings.Find(key);
    }

    /// <summary>A mapping changed in the settings without publishing (clients do not see mappings there).</summary>
    /// <exception cref="IOException">The settings could not be saved.</exception>
    public void Save(FolderMappingKey key, Func<FolderMapping, FolderMapping> change)
    {
        State.ChangeConfig(config => config.FolderMappings.Find(key) is { } found
            ? config with { FolderMappings = config.FolderMappings.With(change(found)) }
            : config, false);
    }

    /// <summary>Whether the machine's link is up.</summary>
    public bool Connected(string machineId)
    {
        return Links.Find(machineId)?.State.IsConnected == true;
    }
}
