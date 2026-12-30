using System.Text.Json;
using System.Text.Json.Serialization;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Protocol.Json;

/// <summary>
///     Every type the protocol carries, as compile-time metadata (System.Text.Json source generation): no reflection,
///     so a NativeAOT client reads and writes the same JSON as the backend. Results, parameters, the notifications, the
///     wire shapes of <see cref="DomainWire" /> and the cases of <see cref="DomainPolymorphism" />'s hierarchies (Domain
///     carries no attributes, so the cases are listed here). A type missing here fails at its first use in every process;
///     the protocol's tests round-trip each one.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web,
    GenerationMode = JsonSourceGenerationMode.Metadata,
    IgnoreReadOnlyProperties = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
// The handshake, the notifications, an answer read as it is (the CLI's launch.settings).
[JsonSerializable(typeof(BackendHello))]
// The machine protocol (MachineProtocol): its handshake and a machine's published state.
[JsonSerializable(typeof(MachineHello))]
[JsonSerializable(typeof(MachineWelcome))]
[JsonSerializable(typeof(MachineState))]
[JsonSerializable(typeof(BackendWelcome))]
[JsonSerializable(typeof(PublishedState))]
[JsonSerializable(typeof(ScriptFailure))]
[JsonSerializable(typeof(HelperSilence))]
[JsonSerializable(typeof(LaunchSettled))]
[JsonSerializable(typeof(UntypedPrompt))]
[JsonSerializable(typeof(PromptOutcome))]
[JsonSerializable(typeof(AgentSessions))]
[JsonSerializable(typeof(AgentTokens))]
[JsonSerializable(typeof(List<AgentToken>))]
[JsonSerializable(typeof(AgentTokenText))]
[JsonSerializable(typeof(MachineProgress))]
[JsonSerializable(typeof(MachinesChange))]
[JsonSerializable(typeof(FoldersChange))]
[JsonSerializable(typeof(JsonElement))]
// The runner's connection (RunnerProtocol).
[JsonSerializable(typeof(RunnerAttach))]
[JsonSerializable(typeof(RunnerWelcome))]
[JsonSerializable(typeof(IdeAttach))]
[JsonSerializable(typeof(IdeWelcome))]
[JsonSerializable(typeof(IdeFolders))]
[JsonSerializable(typeof(IdeTabClosed))]
[JsonSerializable(typeof(IdeOpen))]
[JsonSerializable(typeof(IdeOpenResult))]
[JsonSerializable(typeof(IdeFocusResult))]
[JsonSerializable(typeof(IdeCloseResult))]
[JsonSerializable(typeof(RunnerFocusResult))]
[JsonSerializable(typeof(RunnerStopResult))]
[JsonSerializable(typeof(RunnerTypeResult))]
[JsonSerializable(typeof(OpenedSession))]
[JsonSerializable(typeof(HeadlessRun))]
// Results.
[JsonSerializable(typeof(IReadOnlyList<Machine>))]
[JsonSerializable(typeof(HostKeyOffer))]
[JsonSerializable(typeof(IReadOnlyList<PublicKeyFile>))]
[JsonSerializable(typeof(PublicKeyFile))]
[JsonSerializable(typeof(MachineProbe))]
[JsonSerializable(typeof(MachineRunOutcome))]
[JsonSerializable(typeof(IReadOnlyList<FolderState>))]
[JsonSerializable(typeof(FolderState))]
[JsonSerializable(typeof(MutagenInfo))]
[JsonSerializable(typeof(MutagenSessionInfo))]
[JsonSerializable(typeof(MemoryInfo))]
[JsonSerializable(typeof(ToolkitInfo))]
[JsonSerializable(typeof(ToolkitPreviewInfo))]
[JsonSerializable(typeof(ToolkitMergeResult))]
[JsonSerializable(typeof(ToolkitHistoryPageInfo))]
[JsonSerializable(typeof(ToolkitChangeInfo))]
[JsonSerializable(typeof(ToolkitUndoResult))]
[JsonSerializable(typeof(ToolkitSnapshotData))]
[JsonSerializable(typeof(List<ToolkitWriteData>))]
[JsonSerializable(typeof(IReadOnlyList<ToolkitWriteData>))]
[JsonSerializable(typeof(IReadOnlyList<ToolkitOutcomeData>))]
[JsonSerializable(typeof(IReadOnlyList<ToolkitNotesData>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(IReadOnlyDictionary<string, string>))]
[JsonSerializable(typeof(IReadOnlyList<MemoryImportGroup>))]
[JsonSerializable(typeof(MemoryImportResult))]
[JsonSerializable(typeof(IReadOnlyList<MemoryPageInfo>))]
[JsonSerializable(typeof(MemoryPageText))]
[JsonSerializable(typeof(MemorySaveOutcome))]
[JsonSerializable(typeof(IReadOnlyList<MemoryDiffLine>))]
[JsonSerializable(typeof(List<MemoryImportChoice>))]
[JsonSerializable(typeof(IReadOnlyCollection<MemoryImportChoice>))]
[JsonSerializable(typeof(MachineMemory))]
[JsonSerializable(typeof(List<MemoryRoute>))]
[JsonSerializable(typeof(IReadOnlyList<MemoryRoute>))]
[JsonSerializable(typeof(FolderMapOutcome))]
[JsonSerializable(typeof(CopyRefs))]
[JsonSerializable(typeof(RefMovesOutcome))]
[JsonSerializable(typeof(AccountsChange))]
[JsonSerializable(typeof(SyncReport))]
[JsonSerializable(typeof(SyncDirection))]
[JsonSerializable(typeof(AgentFeed))]
[JsonSerializable(typeof(AgentInstalls))]
[JsonSerializable(typeof(IReadOnlyList<InstallMethod>))]
[JsonSerializable(typeof(IReadOnlyList<RecentSession>))]
[JsonSerializable(typeof(IReadOnlyList<SeedItem>))]
[JsonSerializable(typeof(IReadOnlyList<string>))]
[JsonSerializable(typeof(LaunchOutcome))]
[JsonSerializable(typeof(LaunchCommand))]
[JsonSerializable(typeof(LaunchAppsSnapshot))]
[JsonSerializable(typeof(HelperInstallOutcome))]
[JsonSerializable(typeof(SessionFocusOutcome))]
[JsonSerializable(typeof(SessionStopOutcome))]
[JsonSerializable(typeof(SessionsSnapshot))]
[JsonSerializable(typeof(SwitchPlan))]
[JsonSerializable(typeof(VersionsSnapshot))]
[JsonSerializable(typeof(BrowserInventory))]
[JsonSerializable(typeof(NewBrowserProfile))]
// Parameters.
[JsonSerializable(typeof(BrowserKind))]
[JsonSerializable(typeof(BrowserProfile))]
[JsonSerializable(typeof(AgentInstall))]
[JsonSerializable(typeof(SetupLogin))]
[JsonSerializable(typeof(SetupRequest))]
[JsonSerializable(typeof(CleanData))]
[JsonSerializable(typeof(FolderAnswers))]
[JsonSerializable(typeof(FolderResolution))]
[JsonSerializable(typeof(CopySetup))]
[JsonSerializable(typeof(List<RefMove>))]
[JsonSerializable(typeof(IReadOnlyList<RefMove>))]
[JsonSerializable(typeof(AgentKind))]
[JsonSerializable(typeof(AgentVersionPref))]
[JsonSerializable(typeof(HistoryFolders))]
[JsonSerializable(typeof(HiddenFolders))]
[JsonSerializable(typeof(TelemetryChoices))]
[JsonSerializable(typeof(Hotkey))]
[JsonSerializable(typeof(HotkeyAction))]
[JsonSerializable(typeof(Language))]
[JsonSerializable(typeof(LaunchRequest))]
[JsonSerializable(typeof(List<SeedItem>))]
[JsonSerializable(typeof(IReadOnlyCollection<SeedItem>))]
[JsonSerializable(typeof(List<string>))]
[JsonSerializable(typeof(IReadOnlyCollection<string>))]
[JsonSerializable(typeof(RecentSession))]
[JsonSerializable(typeof(SessionStop))]
[JsonSerializable(typeof(SessionsQuery))]
[JsonSerializable(typeof(SettingsDraft))]
[JsonSerializable(typeof(TerminalTarget))]
[JsonSerializable(typeof(TileLook))]
[JsonSerializable(typeof(TileMode))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(bool?))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(string))]
// The wire shapes of Domain's immutable collections (DomainWire).
[JsonSerializable(typeof(Dictionary<string, TileLook>))]
[JsonSerializable(typeof(DomainWire.HistoryFoldersWire))]
[JsonSerializable(typeof(List<PinnedSession>))]
[JsonSerializable(typeof(Dictionary<AgentKind, AgentVersionPref>))]
[JsonSerializable(typeof(DomainWire.VersionChoicesWire))]
[JsonSerializable(typeof(Dictionary<AgentKind, AgentLaunchConfigs>))]
[JsonSerializable(typeof(DomainWire.LaunchMethodsWire))]
[JsonSerializable(typeof(List<SubscriptionBrowser>))]
// The cases of the closed hierarchies (DomainPolymorphism).
[JsonSerializable(typeof(SwitchPlan.Run))]
[JsonSerializable(typeof(SwitchPlan.ReplaceAgy))]
[JsonSerializable(typeof(SwitchPlan.RemoveFiles))]
[JsonSerializable(typeof(SwitchPlan.Unsupported))]
[JsonSerializable(typeof(LaunchOutcome.Started))]
[JsonSerializable(typeof(LaunchOutcome.FolderMissing))]
[JsonSerializable(typeof(LaunchOutcome.CliMissing))]
[JsonSerializable(typeof(LaunchOutcome.AgentNotFound))]
[JsonSerializable(typeof(LaunchOutcome.AppMissing))]
[JsonSerializable(typeof(LaunchOutcome.HelperMissing))]
[JsonSerializable(typeof(LaunchOutcome.Failed), TypeInfoPropertyName = "LaunchFailed")]
[JsonSerializable(typeof(LaunchOutcome.FolderNotMapped))]
[JsonSerializable(typeof(LaunchOutcome.AccessNotGiven))]
[JsonSerializable(typeof(FolderMapOutcome.Review))]
[JsonSerializable(typeof(FolderMapOutcome.Mapped))]
[JsonSerializable(typeof(FolderMapOutcome.Refused))]
[JsonSerializable(typeof(SessionStopOutcome.NotRunning))]
[JsonSerializable(typeof(SessionStopOutcome.Stopped))]
[JsonSerializable(typeof(SessionStopOutcome.Failed), TypeInfoPropertyName = "StopFailed")]
internal sealed partial class ProtocolJsonContext : JsonSerializerContext;
