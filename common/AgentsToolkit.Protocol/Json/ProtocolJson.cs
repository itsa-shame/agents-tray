using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Configurations;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Protocol.Json;

/// <summary>
///     How the protocol writes Domain's models: camelCase names, enums as camelCase strings (also as dictionary keys),
///     nulls left out, computed properties (no setter) not written, Domain's collections through
///     <see cref="DomainWire" />, its closed hierarchies with a <c>"kind"</c> (<see cref="DomainPolymorphism" />), what
///     stays in the backend left out (<see cref="WireOmissions" />). The
///     metadata comes from <see cref="ProtocolJsonContext" /> only, never from reflection, so a NativeAOT client and the
///     backend agree byte for byte.
/// </summary>
public static class ProtocolJson
{
    public static JsonSerializerOptions Options { get; } = Create();

    /// <summary>The metadata of <typeparamref name="T" /> under <see cref="Options" />; a type the protocol does not carry throws.</summary>
    public static JsonTypeInfo<T> Info<T>()
    {
        return (JsonTypeInfo<T>)Options.GetTypeInfo(typeof(T));
    }

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            IgnoreReadOnlyProperties = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            TypeInfoResolver = ProtocolJsonContext.Default
                .WithAddedModifier(DomainPolymorphism.Apply)
                .WithAddedModifier(WireOmissions.Apply)
        };
        foreach (var converter in EnumConverters()) options.Converters.Add(converter);
        foreach (var converter in DomainWire.Converters) options.Converters.Add(converter);
        options.MakeReadOnly();
        return options;
    }

    /// <summary>
    ///     One converter per enum the protocol carries: the generic converter needs no runtime code generation, the
    ///     non-generic one does.
    /// </summary>
    private static IEnumerable<JsonConverter> EnumConverters()
    {
        return
        [
            Camel<AccountError>(), Camel<AgentKind>(), Camel<AutomationPermission>(), Camel<BackendErrorCode>(),
            Camel<BrowserKind>(),
            Camel<ExistingInstallKind>(), Camel<FlagKind>(), Camel<FolderActivity>(), Camel<FolderConflictKind>(),
            Camel<FolderEntryKind>(), Camel<FolderKeep>(), Camel<FolderPreparation>(), Camel<FolderProblemKind>(),
            Camel<FolderRefusal>(), Camel<FolderSource>(), Camel<LineEndingChoice>(), Camel<HeadlessState>(), Camel<HistoryFolderKind>(), Camel<HotkeyAction>(),
            Camel<HotkeyModifiers>(), Camel<HotkeyProblem>(), Camel<InstallMethod>(), Camel<Language>(),
            Camel<LaunchAppKind>(), Camel<LaunchHelperState>(), Camel<LaunchProblemKind>(), Camel<LaunchSettlement>(),
            Camel<LimitWindow>(), Camel<MachineConnectionState>(), Camel<MemoryProblem>(), Camel<MemoryState>(), Camel<MemoryWriterKind>(), Camel<MemoryDiffLineKind>(), Camel<MemorySaveOutcome>(), Camel<PromptOutcome>(), Camel<RootAccess>(), Camel<RunnerTyping>(), Camel<ServerArchitecture>(), Camel<ServerProblem>(), Camel<SessionStatus>(),
            Camel<SetupAuth>(), Camel<SetupFailureReason>(), Camel<SetupStep>(), Camel<StepState>(),
            Camel<StopAction>(), Camel<SwitchBlock>(), Camel<SyncChangeKind>(), Camel<SyncDirection>(),
            Camel<TerminalTarget>(),
            Camel<TileColor>(), Camel<TileMode>(), Camel<ToolkitKind>(), Camel<ToolkitNoteKind>(), Camel<ToolkitVariantKind>(), Camel<ToolkitChangeKind>(), Camel<ToolkitApplyResult>(), Camel<NotHereReason>(),
            Camel<ToolkitHistoryCause>(), Camel<ToolkitHistoryChange>(), Camel<ToolkitTextKind>(), Camel<ToolkitDiffLineKind>(),
            Camel<TrayVariableWhen>(), Camel<UpdateOwner>()
        ];
    }

    private static JsonConverter Camel<T>() where T : struct, Enum
    {
        return new JsonStringEnumConverter<T>(JsonNamingPolicy.CamelCase);
    }
}
