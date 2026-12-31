using Microsoft.Extensions.Logging;
using Traika.Core.Services.Installations.Models;
using Traika.Core.Services.Remote;
using Traika.Core.Services.ServerSetup.Abstractions;
using Traika.Core.Services.ServerSetup.Archives;
using Traika.Core.Services.ServerSetup.Records;
using Traika.Core.Services.ServerSetup.Sessions;
using Traika.Domain.Agents;

namespace Traika.Core.Services.ServerSetup.Flows;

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
