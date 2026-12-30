using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.WinUI.Resources;

/// <summary>
///     The texts of the shared memory: the Memory page with the store's states and what can keep it from running
///     (docs/shared-memory/PLAN.md). The backend gives kinds and the store's own words; these word the kinds.
/// </summary>
public sealed partial class Texts
{
    public string SettingsMemory => Get();
    public string SearchWordsMemory => Get();
    public string MemoryHelp => Get();
    public string MemoryEnable => Get();
    public string MemoryStateField => Get();
    public string MemoryStateOff => Get();
    public string MemoryStateDownloading => Get();
    public string MemoryStateDownloadingOf => Get();
    public string MemoryStateStarting => Get();
    public string MemoryStateRunning => Get();
    public string MemoryStateFailed => Get();
    public string MemoryVersionField => Get();
    public string MemoryNotDownloaded => Get();
    public string MemoryProgramField => Get();
    public string MemoryDataField => Get();
    public string MemorySizeField => Get();
    public string MemoryAddressField => Get();
    public string MemoryRetry => Get();
    public string MemoryProblemUnsupported => Get();
    public string MemoryProblemDownload => Get();
    public string MemoryProblemHashMismatch => Get();
    public string MemoryProblemInstall => Get();
    public string MemoryProblemSetup => Get();
    public string MemoryProblemStart => Get();
    public string MemoryConnect => Get();
    public string MemoryConnectHelp => Get();
    public string MemoryConnectOff => Get();
    public string MemoryConnectCodex => Get();
    public string MachineMemoryField => Get();
    public string MachineMemoryConnected => Get();
    public string MachineMemoryUnreachable => Get();
    public string MachineMemoryOff => Get();
    public string MachineMemoryNone => Get();
    public string MemoryClean => Get();
    public string MemoryCleanTitle => Get();
    public string MemoryCleanText => Get();
    public string MemoryCleanAccept => Get();
    public string MemoryCleaned => Get();
    public string MemoryImportTitle => Get();
    public string MemoryImportHelp => Get();
    public string MemoryImportFind => Get();
    public string MemoryImportStepFind => Get();
    public string MemoryImportStepChoose => Get();
    public string MemoryImportStepImport => Get();
    public string MemoryImportGroup => Get();
    public string MemoryImportAllProjects => Get();
    public string MemoryImportFilter => Get();
    public string MemoryImportSelectAll => Get();
    public string MemoryImportClear => Get();
    public string MemoryImportTicked => Get();
    public string MemoryImportNoMatch => Get();
    public string MemoryImportScanning => Get();
    public string MemoryImportWorking => Get();
    public string MemoryImportNone => Get();
    public string MemoryImportRun => Get();
    public string MemoryImportDone => Get();
    public string MemoryImportFailed => Get();
    public string MemoryBrowserTitle => Get();
    public string MemoryBrowse => Get();
    public string MemoryBrowseHelp => Get();
    public string MemoryBrowserSearch => Get();
    public string MemoryBrowserRefresh => Get();
    public string MemoryBrowserAllProjects => Get();
    public string MemoryBrowserAllKinds => Get();
    public string MemoryBrowserAllWriters => Get();
    public string MemoryBrowserUpkeep => Get();
    public string MemoryBrowserCount => Get();
    public string MemoryBrowserEmpty => Get();
    public string MemoryBrowserNoMatch => Get();
    public string MemoryBrowserChoose => Get();
    public string MemoryBrowserAscending => Get();
    public string MemoryBrowserDescending => Get();
    public string MemorySortChanged => Get();
    public string MemorySortAdded => Get();
    public string MemorySortTitle => Get();
    public string MemorySortProject => Get();
    public string MemorySortWriter => Get();
    public string MemoryRowAdded => Get();
    public string MemoryRowChanged => Get();
    public string MemoryPageAdded => Get();
    public string MemoryPageChanged => Get();
    public string MemoryPageProject => Get();
    public string MemoryPageKind => Get();
    public string MemoryPagePath => Get();
    public string MemoryPageSession => Get();
    public string MemoryPageVersions => Get();
    public string MemoryVersionNow => Get();
    public string MemoryVersionSame => Get();
    public string MemoryWriterAgent => Get();
    public string MemoryWriterServer => Get();
    public string MemoryWriterImport => Get();
    public string MemoryWriterStore => Get();
    public string MemoryWriterUnknown => Get();
    public string MemoryKindFact => Get();
    public string MemoryKindRule => Get();
    public string MemoryKindDecision => Get();
    public string MemoryKindGotcha => Get();
    public string MemoryKindSession => Get();
    public string MemoryKindReport => Get();
    public string MemoryKindNote => Get();
    public string MemoryEdit => Get();
    public string MemorySave => Get();
    public string MemorySaveOver => Get();
    public string MemoryShowSource => Get();
    public string MemoryShowMarkdown => Get();
    public string MemoryReadOnly => Get();
    public string MemorySessionNote => Get();
    public string MemoryEditConflict => Get();
    public string MemoryDropTitle => Get();
    public string MemoryDropText => Get();
    public string MemoryDropAccept => Get();
    public string MemoryWriterUser => Get();

    /// <summary>What keeps the store from running, in a sentence; empty for a failure without a kind.</summary>
    public string MemoryProblemText(MemoryProblem? problem)
    {
        return problem switch
        {
            MemoryProblem.Unsupported => MemoryProblemUnsupported,
            MemoryProblem.Download => MemoryProblemDownload,
            MemoryProblem.HashMismatch => MemoryProblemHashMismatch,
            MemoryProblem.Install => MemoryProblemInstall,
            MemoryProblem.Setup => MemoryProblemSetup,
            MemoryProblem.Start => MemoryProblemStart,
            _ => ""
        };
    }
}
