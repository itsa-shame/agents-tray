using AgentsToolkit.Core.Services.Installations.Models;
using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.ServerSetup.Abstractions;
using AgentsToolkit.Core.Services.ServerSetup.Archives;
using AgentsToolkit.Core.Services.ServerSetup.Records;
using AgentsToolkit.Core.Services.ServerSetup.Sessions;
using AgentsToolkit.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.ServerSetup.Flows;

/// <summary>What the flows of a setup, an update and a clean work with.</summary>
/// <param name="Build">This tray's build (<c>&lt;Version&gt;+&lt;commit&gt;</c>): the server part's folder and the build verify expects.</param>
/// <param name="Installers">Each agent's own installer script (Linux: its URL and the shell it is piped to).</param>
public sealed record SetupContext(
    IRemoteService Remote,
    ISshRunner Ssh,
    IMachineStore Store,
    IServerVerifier Verifier,
    ServerArchives Archives,
    InstallId InstallId,
    string Build,
    Func<AgentKind, InstallerScripts> Installers,
    SetupSessions Sessions,
    ILogger Logger);
