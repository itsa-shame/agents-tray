using AgentsTray.Core.Services.Installations.Models;
using AgentsTray.Core.Services.Remote;
using AgentsTray.Core.Services.ServerSetup.Abstractions;
using AgentsTray.Core.Services.ServerSetup.Archives;
using AgentsTray.Core.Services.ServerSetup.Records;
using AgentsTray.Core.Services.ServerSetup.Sessions;
using AgentsTray.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Core.Services.ServerSetup.Flows;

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
