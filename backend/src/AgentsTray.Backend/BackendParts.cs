using AgentsTray.Backend.Ide;
using AgentsTray.Backend.Launch;
using AgentsTray.Backend.Machines;
using AgentsTray.Backend.Runners;
using AgentsTray.Backend.Sessions;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Installations;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Core.Services.Remote;
using AgentsTray.Core.Services.ServerSetup;
using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend;

/// <summary>What <see cref="BackendFactory" /> wires for a <see cref="LocalBackend" />: the APIs and what they run on.</summary>
internal sealed record BackendParts(
    IBackendState State,
    IMachinesApi Machines,
    ISessionsApi Sessions,
    ISubscriptionsApi Subscriptions,
    ISettingsApi Settings,
    IInstallationsApi Installations,
    ILaunchApi Launch,
    AppState AppState,
    bool Saved,
    ISessionSource SessionSource,
    IInstallationService InstallationService,
    RunnerRegistry Runners,
    RunnerActions RunnerActions,
    IdeHelperHub IdeHelpers,
    LaunchWatch LaunchWatch,
    IRemoteService Remote,
    BackendMode Mode,
    SshConfigSync? SshConfig,
    MachineLinks? Links,
    IAgentsService Agents,
    TrayCli Cli,
    ServerSetupService? Setup = null,
    IFoldersApi? Folders = null,
    Folders.FolderSync? FolderSync = null);
